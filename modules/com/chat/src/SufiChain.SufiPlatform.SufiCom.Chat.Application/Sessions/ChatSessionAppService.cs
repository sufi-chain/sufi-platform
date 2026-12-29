using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

[Authorize]
public class ChatSessionAppService : ChatAppService, IChatSessionAppService
{
    public const int InboxCandidateLimit = 200;

    protected IChatSessionRepository SessionRepository { get; }
    protected IChatParticipantRepository ParticipantRepository { get; }
    protected ChatSessionManager SessionManager { get; }
    protected IChatUsageGuard UsageGuard { get; }
    protected ChatApplicationMapper Mapper { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected IChatRealtimeNotifier RealtimeNotifier { get; }
    protected IChatParticipantDisplayNameResolver DisplayNameResolver { get; }
    protected IChatSessionDtoEnricher SessionDtoEnricher { get; }
    protected IChatInboxAssistantAccessChecker AssistantAccessChecker { get; }
    protected IChatAssistantWorkspaceResolver AssistantWorkspaceResolver { get; }
    protected IRepository<Channel, Guid> ChannelRepository { get; }

    public ChatSessionAppService(
        IChatSessionRepository sessionRepository,
        IChatParticipantRepository participantRepository,
        ChatSessionManager sessionManager,
        IChatUsageGuard usageGuard,
        ChatApplicationMapper mapper,
        IDistributedEventBus distributedEventBus,
        IChatRealtimeNotifier realtimeNotifier,
        IChatParticipantDisplayNameResolver displayNameResolver,
        IChatSessionDtoEnricher sessionDtoEnricher,
        IChatInboxAssistantAccessChecker assistantAccessChecker,
        IChatAssistantWorkspaceResolver assistantWorkspaceResolver,
        IRepository<Channel, Guid> channelRepository)
    {
        SessionRepository = sessionRepository;
        ParticipantRepository = participantRepository;
        SessionManager = sessionManager;
        UsageGuard = usageGuard;
        Mapper = mapper;
        DistributedEventBus = distributedEventBus;
        RealtimeNotifier = realtimeNotifier;
        DisplayNameResolver = displayNameResolver;
        SessionDtoEnricher = sessionDtoEnricher;
        AssistantAccessChecker = assistantAccessChecker;
        AssistantWorkspaceResolver = assistantWorkspaceResolver;
        ChannelRepository = channelRepository;
    }

    [AllowAnonymous]
    public virtual async Task<ChatSessionDto> CreateAsync(CreateChatSessionInput input)
    {
        await EnsureCanCreateSessionAsync(input.AccessMode);
        if (input.ConversationKind == ConversationKind.Group)
        {
            await CheckPolicyAsync(ChatPermissions.Sessions.CreateGroup);
        }

        if (AssistantAccessChecker.AppliesTo(input))
        {
            await AssistantAccessChecker.EnsureCanAccessAsync(input.AssistantId);
        }

        var usageResult = await UsageGuard.CheckCanStartSessionAsync(new ChatStartSessionContext
        {
            TenantId = CurrentTenant.Id,
            UserId = CurrentUser.Id,
            AnonymousVisitorId = input.AnonymousVisitorId,
            AnonymousClientIpHash = input.AnonymousClientIpHash,
            AccessMode = input.AccessMode,
            ConversationKind = input.ConversationKind,
            ChannelOrigin = input.ChannelOrigin
        });

        await EnsureUsageAllowedAsync(Guid.Empty, usageResult);

        var session = await SessionManager.CreateAsync(
            input.Title,
            input.AccessMode,
            input.ConversationKind,
            input.ChannelOrigin);
        await StampChannelAsync(session, input.ChannelId);
        foreach (var extraProperty in input.ExtraProperties)
        {
            if (ChatSessionExtraPropertyKeys.IsReserved(extraProperty.Key))
            {
                continue;
            }

            session.ExtraProperties[extraProperty.Key] = extraProperty.Value;
        }

        await FillAssistantWorkspaceAsync(input);

        session.SetAssistantContext(
            input.AssistantWorkspaceId,
            input.AssistantWorkspaceName,
            input.AssistantId,
            input.ExternalOrchestration,
            input.Origin);

        if (CurrentUser.Id is Guid creatorId)
        {
            session.AssignCreator(creatorId);
            if (input.ConversationKind == ConversationKind.Assistant &&
                input.AccessMode == AccessMode.PublicAuthenticated &&
                input.Participants.All(item => item.UserId != creatorId))
            {
                input.Participants.Add(new AddChatParticipantInput
                {
                    UserId = creatorId,
                    ParticipantKind = ChatMessageSenderKind.Visitor
                });
            }
        }

        await SessionRepository.InsertAsync(session, autoSave: true);

        foreach (var participantInput in input.Participants)
        {
            await AddParticipantEntityAsync(session, participantInput);
        }

        await PublishSessionCreatedAsync(session);
        var sessionDto = await MapWithParticipantsAsync(session);
        try
        {
            await RealtimeNotifier.NotifySessionUpdatedAsync(sessionDto);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The row is already saved. A realtime failure must not roll the session
            // back or surface as "An error occurred" on the assistant deep link.
            Logger.LogWarning(exception, "Chat session {SessionId} was created but the inbox notification failed.", session.Id);
        }

        return sessionDto;
    }

    public virtual async Task<ChatSessionDto> GetAsync(Guid id)
    {
        var session = await SessionRepository.GetAsync(id);
        await EnsureCanAccessSessionAsync(session);
        return await MapWithParticipantsAsync(session);
    }

    [Authorize(ChatPermissions.Sessions.Manage)]
    public virtual async Task<PagedResultDto<ChatSessionListDto>> GetListAsync(GetChatSessionListInput input)
    {
        // Host operators are not inside a tenant, so the tenant filter would hide every
        // session created under a tenant. Tenant admins stay limited to their own tenant.
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var queryable = await SessionRepository.GetQueryableAsync();
            var filtered = queryable
                .WhereIf(input.Status.HasValue, session => session.Status == input.Status)
                .WhereIf(input.ConversationKind.HasValue, session => session.ConversationKind == input.ConversationKind)
                .WhereIf(input.AccessMode.HasValue, session => session.AccessMode == input.AccessMode)
                .WhereIf(input.QueueId is Guid queueId && queueId != Guid.Empty, session => session.QueueId == input.QueueId)
                .WhereIf(input.ChannelId is Guid channelId && channelId != Guid.Empty, session => session.ChannelId == input.ChannelId);

            List<ChatSession> sessions;
            long totalCount;
            if (string.IsNullOrWhiteSpace(input.Module))
            {
                totalCount = await AsyncExecuter.LongCountAsync(filtered);
                sessions = await AsyncExecuter.ToListAsync(
                    filtered
                        .OrderByDescending(session => session.LastMessageTime ?? session.CreationTime)
                        .ThenByDescending(session => session.Id)
                        .Skip(input.SkipCount)
                        .Take(input.MaxResultCount));
            }
            else
            {
                var window = await AsyncExecuter.ToListAsync(
                    filtered
                        .OrderByDescending(session => session.LastMessageTime ?? session.CreationTime)
                        .ThenByDescending(session => session.Id)
                        .Take(AssistantSessionProperties.ModuleFilterWindow));
                var matched = window
                    .Where(session => AssistantSessionProperties.MatchesModule(session.ExtraProperties, session.Title, input.Module))
                    .ToList();
                totalCount = matched.Count;
                sessions = matched.Skip(input.SkipCount).Take(input.MaxResultCount).ToList();
            }

            var items = sessions.Select(session => Mapper.ToListDto(session)).ToList();
            await FillChannelNamesAsync(items);
            await FillQueueNamesAsync(items);
            await FillContactNamesAsync(items);
            return new PagedResultDto<ChatSessionListDto>(totalCount, items);
        }
    }

    [Authorize(ChatPermissions.Sessions.Close)]
    public virtual async Task CloseAsync(Guid id, CloseChatSessionInput? input = null)
    {
        var session = await SessionRepository.GetAsync(id);
        if (session.Status == ChatSessionStatus.Closed)
        {
            return;
        }

        var closedByUserId = input?.ClosedByUserId ?? CurrentUser.Id;
        await SessionManager.CloseAsync(session, closedByUserId);
        await PublishSessionClosedAsync(session, closedByUserId);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapWithParticipantsAsync(session));
    }

    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task CloseMySessionAsync(Guid id)
    {
        var session = await GetOwnedSessionEntityAsync(id);
        if (session.Status == ChatSessionStatus.Closed)
        {
            return;
        }

        await SessionManager.CloseAsync(session, CurrentUser.Id);
        await PublishSessionClosedAsync(session, CurrentUser.Id);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapWithParticipantsAsync(session));
    }

    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task DeleteMySessionAsync(Guid id)
    {
        var session = await GetOwnedSessionEntityAsync(id);
        await SessionRepository.DeleteAsync(session, autoSave: true);
    }

    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task<ChatSessionDto> UpdateMySessionTitleAsync(Guid id, UpdateChatSessionTitleInput input)
    {
        var session = await GetOwnedSessionEntityAsync(id);
        session.SetTitle(input.Title);
        await SessionRepository.UpdateAsync(session, autoSave: true);
        var sessionDto = await MapWithParticipantsAsync(session);
        await RealtimeNotifier.NotifySessionUpdatedAsync(sessionDto);
        return sessionDto;
    }

    public virtual async Task AddParticipantAsync(Guid sessionId, AddChatParticipantInput input)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        await EnsureCanManageParticipantsAsync(session);
        await SessionManager.EnsureCanAddParticipantAsync(session);
        await AddParticipantEntityAsync(session, input);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapWithParticipantsAsync(session));
    }

    [Authorize(ChatPermissions.Sessions.Manage)]
    public virtual async Task RemoveParticipantAsync(Guid sessionId, Guid participantId)
    {
        var participant = await ParticipantRepository.GetAsync(participantId);
        if (participant.SessionId != sessionId)
        {
            throw new BusinessException(ChatErrorCodes.InvalidParticipant);
        }

        participant.Leave(Clock.Now);
        await ParticipantRepository.UpdateAsync(participant, autoSave: true);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapWithParticipantsAsync(await SessionRepository.GetAsync(sessionId)));
    }
    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task<PagedResultDto<ChatSessionListDto>> GetMySessionsAsync(GetMyChatSessionsInput input)
    {
        if (!CurrentUser.Id.HasValue)
        {
            return new PagedResultDto<ChatSessionListDto>(0, new List<ChatSessionListDto>());
        }

        // The inbox only shows one page. Loading every historical session (and then a
        // participant query per row) is what hung a reload after an assistant deep link.
        var candidateLimit = Math.Clamp(
            Math.Max(input.SkipCount, 0) + Math.Max(input.MaxResultCount, 1),
            1,
            InboxCandidateLimit);

        var participantSessions = await SessionRepository.GetSessionsForParticipantAsync(
            CurrentTenant.Id,
            CurrentUser.Id,
            status: input.Status,
            conversationKind: input.ConversationKind,
            accessMode: input.AccessMode,
            assistantId: input.AssistantId,
            origin: input.Origin,
            externalOrchestration: input.ExternalOrchestration,
            skipCount: 0,
            maxResultCount: candidateLimit);

        var ownedSessions = await SessionRepository.GetSessionsOwnedByUserAsync(
            CurrentTenant.Id,
            CurrentUser.Id.Value,
            input.Status,
            input.ConversationKind,
            input.AccessMode,
            input.AssistantId,
            input.Origin,
            input.ExternalOrchestration,
            skipCount: 0,
            maxResultCount: candidateLimit);

        var allSessions = participantSessions
            .Concat(ownedSessions)
            .GroupBy(s => s.Id)
            .Select(g => g.First())
            .OrderByDescending(s => s.LastMessageTime ?? s.CreationTime)
            .ToList();

        var filtered = allSessions
            .WhereIf(input.Status.HasValue, session => session.Status == input.Status)
            .WhereIf(input.ConversationKind.HasValue, session => session.ConversationKind == input.ConversationKind)
            .WhereIf(input.AccessMode.HasValue, session => session.AccessMode == input.AccessMode)
            .WhereIf(input.AssistantId.HasValue, session => session.GetAssistantId() == input.AssistantId)
            .WhereIf(input.Origin.HasValue, session => session.GetOrigin() == input.Origin)
            .WhereIf(input.ExternalOrchestration.HasValue, session => session.IsExternallyOrchestrated() == input.ExternalOrchestration)
            .ToList();

        var items = new List<ChatSessionListDto>();
        foreach (var session in filtered.Skip(input.SkipCount).Take(input.MaxResultCount))
        {
            var participants = await ParticipantRepository.GetListBySessionAsync(session.Id);
            items.Add(await SessionDtoEnricher.EnrichListItemAsync(session, participants));
        }

        await FillChannelNamesAsync(items);
        return new PagedResultDto<ChatSessionListDto>(filtered.Count, items);
    }

    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task<ChatSessionDto> GetOrCreateDirectSessionAsync(GetOrCreateDirectSessionInput input)
    {
        if (!CurrentUser.Id.HasValue)
        {
            throw new BusinessException(ChatErrorCodes.ParticipantRequired);
        }

        var usageResult = await UsageGuard.CheckCanStartSessionAsync(new ChatStartSessionContext
        {
            TenantId = CurrentTenant.Id,
            UserId = CurrentUser.Id,
            AccessMode = AccessMode.PublicAuthenticated,
            ConversationKind = ConversationKind.Direct,
            ChannelOrigin = input.ChannelOrigin
        });

        await EnsureUsageAllowedAsync(Guid.Empty, usageResult);

        var session = await SessionManager.GetOrCreateDirectSessionAsync(
            CurrentUser.Id.Value,
            input.OtherUserId,
            input.ChannelOrigin);

        await EnsureParticipantDisplayNamesPersistedAsync(session.Id);

        var sessionDto = await MapWithParticipantsAsync(session);
        await RealtimeNotifier.NotifySessionUpdatedAsync(sessionDto);
        return sessionDto;
    }

    [Authorize(ChatPermissions.Sessions.CreateGroup)]
    public virtual async Task<ChatSessionDto> CreateGroupSessionAsync(CreateGroupChatSessionInput input)
    {
        var createInput = new CreateChatSessionInput
        {
            Title = input.Title,
            AccessMode = AccessMode.PublicAuthenticated,
            ConversationKind = ConversationKind.Group,
            ChannelOrigin = input.ChannelOrigin,
            Participants = input.Participants
        };

        if (CurrentUser.Id.HasValue && createInput.Participants.All(participant => participant.UserId != CurrentUser.Id))
        {
            createInput.Participants.Add(new AddChatParticipantInput
            {
                UserId = CurrentUser.Id,
                ParticipantKind = ChatMessageSenderKind.Visitor
            });
        }

        return await CreateAsync(createInput);
    }

    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task<ChatSessionDto> JoinGroupSessionAsync(Guid sessionId)
    {
        if (!CurrentUser.Id.HasValue)
        {
            throw new BusinessException(ChatErrorCodes.ParticipantRequired);
        }

        var session = await SessionRepository.GetAsync(sessionId);
        if (session.ConversationKind != ConversationKind.Group)
        {
            throw new BusinessException(ChatErrorCodes.InvalidParticipant);
        }

        var participants = await ParticipantRepository.GetListBySessionAsync(session.Id);
        var isKnownMember = session.CreatorId == CurrentUser.Id ||
            participants.Any(participant => participant.UserId == CurrentUser.Id);
        if (!isKnownMember)
        {
            throw new AbpAuthorizationException();
        }

        await SessionManager.EnsureCanAddParticipantAsync(session);

        var isParticipant = await ParticipantRepository.IsParticipantAsync(session.Id, CurrentUser.Id);
        if (!isParticipant)
        {
            await AddParticipantEntityAsync(session, new AddChatParticipantInput
            {
                UserId = CurrentUser.Id,
                ParticipantKind = ChatMessageSenderKind.Visitor
            });
        }

        var sessionDto = await MapWithParticipantsAsync(session);
        await RealtimeNotifier.NotifySessionUpdatedAsync(sessionDto);
        return sessionDto;
    }

    [Authorize(ChatPermissions.Inbox.User)]
    public virtual async Task LeaveGroupSessionAsync(Guid sessionId)
    {
        if (!CurrentUser.Id.HasValue)
        {
            return;
        }

        var participants = await ParticipantRepository.GetListBySessionAsync(sessionId);
        var participant = participants.FirstOrDefault(item => item.UserId == CurrentUser.Id && item.LeftAt == null);
        if (participant == null)
        {
            return;
        }

        participant.Leave(Clock.Now);
        await ParticipantRepository.UpdateAsync(participant, autoSave: true);
        await RealtimeNotifier.NotifySessionUpdatedAsync(await MapWithParticipantsAsync(await SessionRepository.GetAsync(sessionId)));
    }

    protected virtual async Task AddParticipantEntityAsync(ChatSession session, AddChatParticipantInput input)
    {
        var displayName = input.DisplayName;
        if (displayName.IsNullOrWhiteSpace() && input.UserId.HasValue)
        {
            displayName = await DisplayNameResolver.ResolveAsync(input.UserId.Value);
        }

        await ParticipantRepository.InsertAsync(
            new ChatParticipant(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                session.Id,
                input.ParticipantKind,
                Clock.Now,
                input.UserId,
                input.AnonymousVisitorId,
                displayName),
            autoSave: true);
    }

    protected virtual async Task<ChatSessionDto> MapWithParticipantsAsync(ChatSession session)
    {
        var participants = await ParticipantRepository.GetListBySessionAsync(session.Id);
        var dto = await SessionDtoEnricher.EnrichAsync(session, participants);
        dto.ChannelName = await FindChannelNameAsync(dto.ChannelId);
        dto.QueueName = await FindQueueNameAsync(dto.QueueId);
        await FillContactNameAsync(dto);
        return dto;
    }

    protected virtual async Task StampChannelAsync(ChatSession session, Guid? channelId)
    {
        if (channelId is null || channelId == Guid.Empty)
        {
            return;
        }

        var channel = await ChannelRepository.FindAsync(channelId.Value);
        if (channel == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.ChannelNotFound);
        }

        ChannelOwnership.Ensure(channel.TenantId, session.TenantId, SufiComDomainErrorCodes.ChannelNotFound);
        session.AssignChannel(channel.Id);
        if (channel.DefaultQueueId is Guid queueId && queueId != Guid.Empty)
        {
            session.AssignQueue(queueId);
        }
    }

    [Authorize]
    public virtual async Task<PagedResultDto<ChatSessionListDto>> GetOperatorInboxAsync(GetOperatorInboxInput input)
    {
        await EnsureOperatorInboxAsync();
        var seesAll = await SeesAllChannelTeamsAsync();
        var teamIds = seesAll ? new List<Guid>() : await GetCurrentUserTeamIdsAsync();

        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var channelsOn = await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Channels);
            var channelIds = new List<Guid>();
            if (channelsOn)
            {
                var visible = OperatorInboxChannels.ForInbox(await ChannelRepository.GetListAsync(), teamIds, seesAll);
                channelIds = visible.Select(channel => channel.Id).ToList();
                if (input.ChannelId is Guid requested && requested != Guid.Empty)
                {
                    channelIds = channelIds.Where(id => id == requested).ToList();
                }
            }

            var restrictToChannel = input.ChannelId is Guid requestedChannel && requestedChannel != Guid.Empty;
            var queryable = await SessionRepository.GetQueryableAsync();
            var filtered = queryable.Where(session =>
                (session.ChannelId != null && channelIds.Contains(session.ChannelId.Value)) ||
                (!restrictToChannel &&
                 session.ChannelId == null &&
                 session.ConversationKind == ConversationKind.Email));
            var totalCount = await AsyncExecuter.LongCountAsync(filtered);
            var sessions = await AsyncExecuter.ToListAsync(
                filtered
                    .OrderByDescending(session => session.LastMessageTime ?? session.CreationTime)
                    .ThenByDescending(session => session.Id)
                    .Skip(input.SkipCount)
                    .Take(input.MaxResultCount));
            var items = sessions.Select(session => Mapper.ToListDto(session)).ToList();
            await FillChannelNamesAsync(items);
            await FillQueueNamesAsync(items);
            await FillContactNamesAsync(items);
            return new PagedResultDto<ChatSessionListDto>(totalCount, items);
        }
    }

    [Authorize]
    public virtual async Task<List<ChatInboxChannelDto>> GetOperatorChannelsAsync()
    {
        await EnsureOperatorInboxAsync();
        var seesAll = await SeesAllChannelTeamsAsync();
        var teamIds = seesAll ? new List<Guid>() : await GetCurrentUserTeamIdsAsync();
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Channels))
            {
                return new List<ChatInboxChannelDto>();
            }

            var visible = OperatorInboxChannels.ForInbox(await ChannelRepository.GetListAsync(), teamIds, seesAll);
            return await MapChannelsAsync(visible);
        }
    }

    [Authorize]
    public virtual async Task<List<ChatInboxChannelDto>> GetTransferChannelsAsync()
    {
        await EnsureOperatorInboxAsync();
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Channels))
            {
                return new List<ChatInboxChannelDto>();
            }

            return await MapChannelsAsync(OperatorInboxChannels.ForTransfer(await ChannelRepository.GetListAsync()));
        }
    }

    [Authorize]
    public virtual async Task<ChatSessionDto> TransferToChannelAsync(Guid id, TransferChatSessionInput input)
    {
        await EnsureOperatorInboxAsync();
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Channels))
        {
            throw new AbpAuthorizationException();
        }

        if (input.ChannelId == Guid.Empty)
        {
            throw new BusinessException(ChatErrorCodes.ChannelNotFound);
        }

        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var session = await SessionRepository.GetAsync(id);
            await EnsureCanSeeSessionChannelAsync(session);
            var channel = await ChannelRepository.FindAsync(input.ChannelId);
            if (channel == null)
            {
                throw new BusinessException(ChatErrorCodes.ChannelNotFound);
            }

            ChannelOwnership.Ensure(channel.TenantId, session.TenantId, ChatErrorCodes.ChannelNotFound);
            if (!channel.IsEnabled)
            {
                throw new BusinessException(ChatErrorCodes.ChannelDisabled);
            }

            if (channel.DefaultQueueId is not Guid queueId || queueId == Guid.Empty)
            {
                throw new BusinessException(ChatErrorCodes.ChannelHasNoQueue);
            }

            var fromChannelId = session.ChannelId;
            var fromQueueId = session.QueueId;
            session.AssignChannel(channel.Id);
            session.AssignQueue(queueId);
            await SessionRepository.UpdateAsync(session, autoSave: true);
            await DistributedEventBus.PublishAsync(new ChatSessionTransferredEto
            {
                Id = GuidGenerator.Create(),
                SessionId = session.Id,
                TenantId = session.TenantId,
                FromChannelId = fromChannelId,
                ToChannelId = channel.Id,
                FromQueueId = fromQueueId,
                ToQueueId = queueId,
                TransferredAt = Clock.Now,
                OccurredAt = Clock.Now
            });

            var dto = await MapWithParticipantsAsync(session);
            await RealtimeNotifier.NotifySessionUpdatedAsync(dto);
            try
            {
                await RealtimeNotifier.NotifyOperatorQueueChangedAsync();
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Operator queue refresh failed after transferring session {SessionId}.", session.Id);
            }

            return dto;
        }
    }

    protected virtual async Task FillChannelNamesAsync(List<ChatSessionListDto> items)
    {
        var ids = items
            .Where(item => item.ChannelId is Guid id && id != Guid.Empty)
            .Select(item => item.ChannelId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var channels = await ChannelRepository.GetListAsync(channel => ids.Contains(channel.Id));
        var names = channels.ToDictionary(channel => channel.Id, channel => channel.Name);
        foreach (var item in items)
        {
            if (item.ChannelId is Guid id && names.TryGetValue(id, out var name))
            {
                item.ChannelName = name;
            }
        }
    }

    protected virtual async Task FillQueueNamesAsync(List<ChatSessionListDto> items)
    {
        var ids = items
            .Where(item => item.QueueId is Guid id && id != Guid.Empty)
            .Select(item => item.QueueId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var queues = LazyServiceProvider.LazyGetService<IRepository<OperatorQueue, Guid>>();
        if (queues == null)
        {
            return;
        }

        var rows = await queues.GetListAsync(queue => ids.Contains(queue.Id));
        var names = rows.ToDictionary(queue => queue.Id, queue => queue.Name);
        foreach (var item in items)
        {
            if (item.QueueId is Guid id && names.TryGetValue(id, out var name))
            {
                item.QueueName = name;
            }
        }
    }

    protected virtual async Task<string?> FindQueueNameAsync(Guid? queueId)
    {
        if (queueId is null || queueId == Guid.Empty)
        {
            return null;
        }

        var queues = LazyServiceProvider.LazyGetService<IRepository<OperatorQueue, Guid>>();
        if (queues == null)
        {
            return null;
        }

        var queue = await queues.FindAsync(queueId.Value);
        return queue?.Name;
    }

    protected virtual async Task FillContactNamesAsync(List<ChatSessionListDto> items)
    {
        var names = await LoadContactNamesAsync(items
            .Where(item => item.ContactId is Guid id && id != Guid.Empty)
            .Select(item => item.ContactId!.Value)
            .Distinct()
            .ToList());
        foreach (var item in items)
        {
            if (item.ContactId is Guid id && names.TryGetValue(id, out var name))
            {
                item.ContactDisplayName = name;
            }
        }
    }

    protected virtual async Task FillContactNameAsync(ChatSessionDto dto)
    {
        if (dto.ContactId is not Guid id || id == Guid.Empty)
        {
            return;
        }

        var names = await LoadContactNamesAsync(new[] { id });
        if (names.TryGetValue(id, out var name))
        {
            dto.ContactDisplayName = name;
        }
    }

    protected virtual async Task<Dictionary<Guid, string>> LoadContactNamesAsync(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var matcher = LazyServiceProvider.LazyGetService<IChannelSenderContactMatcher>();
        if (matcher == null)
        {
            return new Dictionary<Guid, string>();
        }

        var contacts = await matcher.GetManyAsync(ids);
        return contacts.ToDictionary(contact => contact.Id, contact => contact.DisplayName);
    }

    protected virtual async Task<string?> FindChannelNameAsync(Guid? channelId)
    {
        if (channelId is null || channelId == Guid.Empty)
        {
            return null;
        }

        var channel = await ChannelRepository.FindAsync(channelId.Value);
        return channel?.Name;
    }

    protected virtual async Task EnsureParticipantDisplayNamesPersistedAsync(Guid sessionId)
    {
        var participants = await ParticipantRepository.GetListBySessionAsync(sessionId);
        foreach (var participant in participants)
        {
            if (!participant.DisplayName.IsNullOrWhiteSpace() || !participant.UserId.HasValue)
            {
                continue;
            }

            var displayName = await DisplayNameResolver.ResolveAsync(participant.UserId.Value);
            if (displayName.IsNullOrWhiteSpace())
            {
                continue;
            }

            participant.SetDisplayName(displayName);
            await ParticipantRepository.UpdateAsync(participant, autoSave: true);
        }
    }

    protected virtual async Task<ChatSession> GetOwnedSessionEntityAsync(Guid sessionId)
    {
        if (!CurrentUser.Id.HasValue)
        {
            throw new AbpAuthorizationException();
        }

        var session = await SessionRepository.GetAsync(sessionId);
        if (session.CreatorId != CurrentUser.Id)
        {
            throw new AbpAuthorizationException();
        }

        return session;
    }

    protected virtual async Task EnsureCanManageParticipantsAsync(ChatSession session)
    {
        if (await AuthorizationService.IsGrantedAsync(ChatPermissions.Sessions.Manage))
        {
            return;
        }

        if (session.ConversationKind != ConversationKind.Group)
        {
            throw new AbpAuthorizationException();
        }

        if (!CurrentUser.Id.HasValue)
        {
            throw new AbpAuthorizationException();
        }

        if (session.CreatorId != CurrentUser.Id &&
            !await AuthorizationService.IsGrantedAsync(ChatPermissions.Inbox.Manage))
        {
            throw new AbpAuthorizationException();
        }

        if (!await ParticipantRepository.IsParticipantAsync(session.Id, CurrentUser.Id))
        {
            throw new AbpAuthorizationException();
        }
    }

    protected virtual async Task EnsureCanCreateSessionAsync(AccessMode accessMode)
    {
        if (accessMode == AccessMode.PublicAnonymous)
        {
            return;
        }

        if (await IsGrantedAnyAsync(
                ChatPermissions.Sessions.Create,
                ChatPermissions.Inbox.User,
                ChatPermissions.Inbox.Operator,
                ChatPermissions.Inbox.Admin))
        {
            return;
        }

        await CheckPolicyAsync(ChatPermissions.Sessions.Create);
    }

    protected virtual async Task EnsureOperatorInboxAsync()
    {
        if (await IsGrantedAnyAsync(
                ChatPermissions.Inbox.Operator,
                ChatPermissions.Inbox.Admin,
                ChatPermissions.Sessions.Manage))
        {
            return;
        }

        throw new AbpAuthorizationException();
    }

    protected virtual Task<bool> SeesAllChannelTeamsAsync()
    {
        return IsGrantedAnyAsync(ChatPermissions.Inbox.Admin, ChatPermissions.Sessions.Manage);
    }

    protected virtual async Task<List<Guid>> GetCurrentUserTeamIdsAsync()
    {
        if (CurrentUser.Id is not Guid userId || userId == Guid.Empty)
        {
            return new List<Guid>();
        }

        var users = LazyServiceProvider.LazyGetRequiredService<IIdentityUserRepository>();
        var units = await users.GetOrganizationUnitsAsync(userId);
        return units.Select(unit => unit.Id).ToList();
    }

    protected virtual async Task EnsureCanSeeSessionChannelAsync(ChatSession session)
    {
        if (await SeesAllChannelTeamsAsync())
        {
            return;
        }

        if (session.ChannelId is not Guid channelId || channelId == Guid.Empty)
        {
            throw new AbpAuthorizationException();
        }

        var channel = await ChannelRepository.FindAsync(channelId);
        var teamIds = await GetCurrentUserTeamIdsAsync();
        if (channel?.OwningTeamId is Guid teamId && teamIds.Contains(teamId))
        {
            return;
        }

        throw new AbpAuthorizationException();
    }

    protected virtual async Task<List<ChatInboxChannelDto>> MapChannelsAsync(IReadOnlyList<Channel> channels)
    {
        var queueIds = channels
            .Where(channel => channel.DefaultQueueId is Guid id && id != Guid.Empty)
            .Select(channel => channel.DefaultQueueId!.Value)
            .Distinct()
            .ToList();
        var names = new Dictionary<Guid, string>();
        if (queueIds.Count > 0)
        {
            var queues = LazyServiceProvider.LazyGetService<IRepository<OperatorQueue, Guid>>();
            if (queues != null)
            {
                var rows = await queues.GetListAsync(queue => queueIds.Contains(queue.Id));
                names = rows.ToDictionary(queue => queue.Id, queue => queue.Name);
            }
        }

        return channels.Select(channel => new ChatInboxChannelDto
        {
            Id = channel.Id,
            Name = channel.Name,
            QueueId = channel.DefaultQueueId,
            QueueName = channel.DefaultQueueId is Guid id && names.TryGetValue(id, out var name) ? name : null
        }).ToList();
    }

    protected virtual async Task EnsureUsageAllowedAsync(Guid sessionId, ChatUsageCheckResult result)
    {
        if (!result.IsAllowed)
        {
            if (sessionId != Guid.Empty)
            {
                await RealtimeNotifier.NotifyUsageLimitExceededAsync(sessionId, Mapper.ToDto(result));
            }

            // Use the registered LocalizationKey so ABP renders a localized message; the raw
            // ReasonCode is not a localization key and produced a bare parameterless exception.
            throw new BusinessException(result.LocalizationKey ?? ChatErrorCodes.UsageLimitExceeded);
        }
    }

    /// <summary>
    /// Stores the workspace id when the caller named a workspace or hooshvare but did not pass the id.
    /// A session with neither hint keeps the previous behavior and does not pick a workspace on its own.
    /// </summary>
    protected virtual async Task FillAssistantWorkspaceAsync(CreateChatSessionInput input)
    {
        if (input.ConversationKind != ConversationKind.Assistant)
        {
            return;
        }

        var needsWorkspaceId = !input.AssistantWorkspaceId.HasValue || input.AssistantWorkspaceId.Value == Guid.Empty;
        var hasHint = !string.IsNullOrWhiteSpace(input.AssistantWorkspaceName)
            || (input.AssistantId.HasValue && input.AssistantId.Value != Guid.Empty);
        if (!needsWorkspaceId || !hasHint)
        {
            return;
        }

        var resolved = await AssistantWorkspaceResolver.ResolveAsync(new ChatAssistantWorkspaceResolveContext
        {
            AssistantWorkspaceId = input.AssistantWorkspaceId,
            AssistantWorkspaceName = input.AssistantWorkspaceName,
            AssistantId = input.AssistantId,
            AccessMode = input.AccessMode,
            ConversationKind = input.ConversationKind
        });

        if (resolved.WorkspaceId.HasValue && resolved.WorkspaceId.Value != Guid.Empty)
        {
            input.AssistantWorkspaceId = resolved.WorkspaceId;
        }

        if (string.IsNullOrWhiteSpace(input.AssistantWorkspaceName) &&
            !string.IsNullOrWhiteSpace(resolved.WorkspaceName))
        {
            input.AssistantWorkspaceName = resolved.WorkspaceName;
        }
    }

    protected virtual async Task PublishSessionCreatedAsync(ChatSession session)
    {
        await DistributedEventBus.PublishAsync(new ChatSessionCreatedEto
        {
            Id = GuidGenerator.Create(),
            SessionId = session.Id,
            TenantId = session.TenantId,
            Title = session.Title,
            AccessMode = session.AccessMode,
            ConversationKind = session.ConversationKind,
            ChannelOrigin = session.ChannelOrigin,
            ChannelId = session.ChannelId,
            QueueId = session.QueueId,
            ContactId = session.ContactId,
            CreatedAt = session.CreationTime,
            OccurredAt = session.CreationTime
        });
    }

    protected virtual async Task PublishSessionClosedAsync(ChatSession session, Guid? closedByUserId)
    {
        await DistributedEventBus.PublishAsync(new ChatSessionClosedEto
        {
            Id = GuidGenerator.Create(),
            SessionId = session.Id,
            TenantId = session.TenantId,
            ClosedByUserId = closedByUserId,
            ClosedAt = Clock.Now,
            OccurredAt = Clock.Now
        });
    }
}
