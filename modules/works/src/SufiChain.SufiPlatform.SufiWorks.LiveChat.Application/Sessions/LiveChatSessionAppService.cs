using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.Authorization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Transcripts;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Volo.Abp;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

public class LiveChatSessionAppService : SufiApplicationService, ILiveChatSessionAppService
{
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ILiveChatHandoffAuditRepository _auditRepository;
    private readonly ILiveChatHandoffService _handoffService;
    private readonly ILiveChatQueueService _queueService;
    private readonly ILiveChatChatIntegration _chatIntegration;
    private readonly IHelpDeskAiWorkspaceRuntimeResolver _workspaceRuntimeResolver;
    private readonly IChatRealtimeNotifier _realtimeNotifier;
    private readonly ILiveChatSessionSweepService _sweepService;

    public LiveChatSessionAppService(
        ILiveChatSessionProfileRepository sessionRepository,
        ILiveChatHandoffAuditRepository auditRepository,
        ILiveChatHandoffService handoffService,
        ILiveChatQueueService queueService,
        ILiveChatChatIntegration chatIntegration,
        IHelpDeskAiWorkspaceRuntimeResolver workspaceRuntimeResolver,
        IChatRealtimeNotifier realtimeNotifier,
        ILiveChatSessionSweepService sweepService)
    {
        _sessionRepository = sessionRepository;
        _auditRepository = auditRepository;
        _handoffService = handoffService;
        _queueService = queueService;
        _chatIntegration = chatIntegration;
        _workspaceRuntimeResolver = workspaceRuntimeResolver;
        _realtimeNotifier = realtimeNotifier;
        _sweepService = sweepService;
    }

    // ---------- Detail / listing ----------

    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual async Task<LiveChatSessionDto> GetAsync(Guid id)
    {
        var profile = await _sessionRepository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);
        return await MapToDetailDtoAsync(profile);
    }

    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual async Task<PagedResultDto<LiveChatSessionListDto>> GetListAsync(GetLiveChatSessionsInput input)
    {
        // Load a generous window then filter in-memory (sessions are bounded per tenant/inbox).
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (input.ProjectId.HasValue)
        {
            scope.Ensure(input.ProjectId);
        }

        var raw = (await LoadProfilesAsync(input)).WhereAllowed(scope, profile => profile.ProjectId).ToList();

        var filtered = ApplySessionFilters(raw, input)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        var totalCount = ApplySessionFilters(raw, input).Count();
        return new PagedResultDto<LiveChatSessionListDto>(totalCount, filtered.Select(MapToListDto).ToList());
    }

    // ---------- Queue (derived) ----------

    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual async Task<PagedResultDto<LiveChatQueueListDto>> GetWaitingQueueAsync(GetWaitingQueueInput input)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var warnMinutes = await SettingProvider.GetAsync(
            HelpDeskSettings.LiveChatQueueWaitWarnMinutes,
            input.WaitWarnMinutes);
        var items = (await _queueService.GetWaitingAsync(
            input.InboxId,
            warnMinutes,
            maxResultCount: input.SkipCount + input.MaxResultCount))
            .WhereAllowed(scope, item => item.ProjectId)
            .ToList();

        var paged = items
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(MapQueueItem)
            .ToList();

        return new PagedResultDto<LiveChatQueueListDto>(items.Count, paged);
    }

    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual async Task<PagedResultDto<LiveChatQueueListDto>> GetMyActiveAsync(Guid? inboxId = null, int maxResultCount = 100)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var items = (await _queueService.GetMyActiveAsync(CurrentUser.Id ?? Guid.Empty, maxResultCount, inboxId: inboxId))
            .WhereAllowed(scope, item => item.ProjectId)
            .ToList();
        return new PagedResultDto<LiveChatQueueListDto>(items.Count, items.Select(MapQueueItem).ToList());
    }

    [Authorize(LiveChatPermissions.Sessions.View)]
    public virtual async Task<PagedResultDto<LiveChatQueueListDto>> GetAiActiveAsync(Guid? inboxId = null, int maxResultCount = 100)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var items = (await _queueService.GetAiActiveAsync(inboxId, maxResultCount))
            .WhereAllowed(scope, item => item.ProjectId)
            .ToList();
        return new PagedResultDto<LiveChatQueueListDto>(items.Count, items.Select(MapQueueItem).ToList());
    }

    // ---------- Transcript ----------

    [Authorize(LiveChatPermissions.ViewTranscripts)]
    public virtual async Task<LiveChatTranscriptDto> GetTranscriptAsync(GetLiveChatTranscriptInput input)
    {
        var profile = await _sessionRepository.GetAsync(input.SessionProfileId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);

        var transcript = await _chatIntegration.ExportTranscriptAsync(
            profile.ChatSessionId,
            includeInternal: input.IncludeInternal);

        return new LiveChatTranscriptDto
        {
            Id = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            Session = transcript.Session,
            Messages = transcript.Messages,
            Links = transcript.Links,
            ExportedAt = transcript.ExportedAt
        };
    }

    // ---------- Operator composer (server-side Chat send; client never touches Chat) ----------

    [Authorize(LiveChatPermissions.Handoff.Default)]
    public virtual async Task<ChatMessageDto> SendOperatorReplyAsync(Guid id, SendOperatorReplyInput input)
    {
        var profile = await _sessionRepository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);

        // Public replies require Operator ownership; internal notes may be left in any open mode.
        if (!input.IsInternal && profile.HandoffMode != HandoffMode.Operator)
        {
            throw new BusinessException(LiveChatErrorCodes.InvalidHandoffTransition)
                .WithData("Reason", "Operator reply requires an Operator-mode session");
        }

        var hasContent = !string.IsNullOrWhiteSpace(input.Body) ||
                         input.AttachmentFileIds.Count > 0 ||
                         input.Metadata != null;

        if (!hasContent)
        {
            return new ChatMessageDto
            {
                SessionId = profile.ChatSessionId,
                Body = input.Body ?? string.Empty,
                SenderKind = ChatMessageSenderKind.Operator,
                IsInternal = input.IsInternal,
                AttachmentFileIds = input.AttachmentFileIds?.ToList() ?? []
            };
        }

        return await _chatIntegration.SendOperatorReplyAsync(
            profile.ChatSessionId,
            CurrentUser.Id ?? Guid.Empty,
            input.Body,
            sessionProfileId: profile.Id,
            attachmentFileIds: input.AttachmentFileIds,
            metadata: input.Metadata,
            isInternal: input.IsInternal);
    }

   // ---------- Handoff commands (delegate to ILiveChatHandoffService) ----------

   /// <summary>
   /// Broadcasts a queue-changed notification to all connected operator consoles.
   /// Best-effort: realtime failures never block the handoff.
   /// </summary>
   protected virtual async Task NotifyQueueChangedAsync()
   {
       try
       {
           await _realtimeNotifier.NotifyOperatorQueueChangedAsync();
       }
       catch
       {
           // Realtime is optional; the fallback poll keeps consoles in sync.
       }
   }

   [Authorize(LiveChatPermissions.Handoff.Default)]
   public virtual async Task<LiveChatSessionDto> ClaimAsync(Guid id)
   {
       await EnsureSessionProjectAsync(id);
       var profile = await _handoffService.ClaimAsync(id, CurrentUser.Id);
       await NotifyQueueChangedAsync();
       return await MapToDetailDtoAsync(profile);
   }

   [Authorize(LiveChatPermissions.Handoff.Transfer)]
   public virtual async Task<LiveChatSessionDto> TransferToOperatorAsync(Guid id, TransferToOperatorInput input)
   {
       await EnsureSessionProjectAsync(id);
       var profile = await _handoffService.TransferToOperatorAsync(id, input.OperatorUserId, CurrentUser.Id);
       await NotifyQueueChangedAsync();
       return await MapToDetailDtoAsync(profile);
   }

   [Authorize(LiveChatPermissions.Handoff.TakeOver)]
   public virtual async Task<LiveChatSessionDto> TakeOverAsync(Guid id)
   {
       await EnsureSessionProjectAsync(id);
       var profile = await _handoffService.TakeOverAsync(id, CurrentUser.Id);
       await NotifyQueueChangedAsync();
       return await MapToDetailDtoAsync(profile);
   }

   [Authorize(LiveChatPermissions.Handoff.GiveToAi)]
   public virtual async Task<LiveChatSessionDto> TransferToAiAsync(Guid id, TransferToAiInput input)
   {
       await EnsureSessionProjectAsync(id);
       var profile = await _handoffService.TransferToAiAsync(id, input.WorkspaceId, CurrentUser.Id);
       await NotifyQueueChangedAsync();
       return await MapToDetailDtoAsync(profile);
   }

   [Authorize(LiveChatPermissions.Handoff.Default)]
   public virtual async Task<LiveChatSessionDto> ReturnToWaitingAsync(Guid id)
   {
       await EnsureSessionProjectAsync(id);
       var profile = await _handoffService.ReturnToWaitingAsync(id, LiveChatHandoffReason.OperatorLeft, CurrentUser.Id);
       await NotifyQueueChangedAsync();
       return await MapToDetailDtoAsync(profile);
   }

   [Authorize(LiveChatPermissions.Sessions.Close)]
   public virtual async Task<LiveChatSessionDto> CloseAsync(Guid id)
   {
       await EnsureSessionProjectAsync(id);
       var profile = await _handoffService.CloseAsync(id, CurrentUser.Id);
       await _chatIntegration.CloseChatSessionAsync(profile.ChatSessionId, CurrentUser.Id);
       await NotifyQueueChangedAsync();
       return await MapToDetailDtoAsync(profile);
    }

    /// <summary>
    /// Admin bulk-close for abandoned/open dev-test sessions. When
    /// <paramref name="input"/>.<see cref="BulkCloseSessionsInput.CloseAllOpen"/> is true,
    /// every still-open session is closed; otherwise only sessions idle since before
    /// <see cref="BulkCloseSessionsInput.OlderThanUtc"/> are closed. Delegates to the sweep
    /// service so the canonical close path (handoff + Chat integration + realtime) is reused.
    /// </summary>
    [Authorize(LiveChatPermissions.Sessions.Close)]
    public virtual async Task<CloseStaleSessionsResultDto> BulkCloseAsync(BulkCloseSessionsInput input)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (!scope.IsUnrestricted)
        {
            throw new AbpAuthorizationException(HelpDeskErrorCodes.ProjectAccessDenied, HelpDeskErrorCodes.ProjectAccessDenied);
        }

        var sweepInput = new CloseStaleSessionsInput
        {
            MaxResultCount = input.MaxResultCount
        };

        if (input.CloseAllOpen)
        {
            sweepInput.WaitingIdleSinceUtc = DateTime.MaxValue;
            sweepInput.ActiveIdleSinceUtc = DateTime.MaxValue;
        }
        else if (input.OlderThanUtc is { } cutoff)
        {
            sweepInput.WaitingIdleSinceUtc = cutoff;
            sweepInput.ActiveIdleSinceUtc = cutoff;
        }

        return await _sweepService.CloseStaleSessionsAsync(sweepInput);
    }

    protected virtual async Task EnsureSessionProjectAsync(Guid sessionProfileId)
    {
        var profile = await _sessionRepository.GetAsync(sessionProfileId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);
    }

    // ---------- Helpers ----------

    protected virtual async Task<List<LiveChatSessionProfile>> LoadProfilesAsync(GetLiveChatSessionsInput input)
    {
        // Cheapest derived read: waiting queue by inbox, active-by-operator, or AI-active.
        if (input.ClosedOnly is true)
        {
            return await _sessionRepository.GetClosedAsync(
                input.InboxId,
                maxResultCount: input.SkipCount + input.MaxResultCount + 1);
        }

        if (input.HandoffMode == HandoffMode.Waiting)
        {
            return await _sessionRepository.GetWaitingQueueAsync(input.InboxId, operatorUserId: null, maxResultCount: input.SkipCount + input.MaxResultCount + 1);
        }

        if (input.AssignedOperatorId.HasValue && input.HandoffMode == HandoffMode.Operator)
        {
            return await _sessionRepository.GetActiveByOperatorAsync(input.AssignedOperatorId.Value, maxResultCount: input.SkipCount + input.MaxResultCount + 1);
        }

        if (input.HandoffMode == HandoffMode.Ai)
        {
            return await _sessionRepository.GetAiActiveAsync(input.InboxId, maxResultCount: input.SkipCount + input.MaxResultCount + 1);
        }

        // Fallback: active operator queue for the current user when no specific filter.
        return await _sessionRepository.GetActiveByOperatorAsync(CurrentUser.Id ?? Guid.Empty, maxResultCount: input.SkipCount + input.MaxResultCount + 1);
    }

    protected virtual IEnumerable<LiveChatSessionProfile> ApplySessionFilters(IEnumerable<LiveChatSessionProfile> profiles, GetLiveChatSessionsInput input)
    {
        var query = profiles.AsEnumerable();

        if (input.ProjectId.HasValue)
        {
            query = query.Where(p => p.ProjectId == input.ProjectId.Value);
        }

        if (input.InboxId.HasValue)
        {
            query = query.Where(p => p.InboxId == input.InboxId.Value);
        }

        if (input.HandoffMode.HasValue)
        {
            query = query.Where(p => p.HandoffMode == input.HandoffMode.Value);
        }

        if (input.AssignedOperatorId.HasValue)
        {
            query = query.Where(p => p.AssignedOperatorId == input.AssignedOperatorId.Value);
        }

        if (input.IsAnonymous.HasValue)
        {
            query = query.Where(p => p.IsAnonymous == input.IsAnonymous.Value);
        }

        if (input.ActiveOnly is true)
        {
            query = query.Where(p => p.ClosedAt == null);
        }

        if (input.ClosedOnly is true)
        {
            query = query.Where(p => p.ClosedAt != null);
        }

        return query;
    }

    protected virtual LiveChatQueueListDto MapQueueItem(LiveChatQueueItem item)
    {
        return new LiveChatQueueListDto
        {
            Id = item.SessionProfileId,
            ChatSessionId = item.ChatSessionId,
            InboxId = item.InboxId,
            ProjectId = item.ProjectId,
            HandoffMode = item.HandoffMode,
            AssignedOperatorId = item.AssignedOperatorId,
            VisitorDisplayName = item.VisitorDisplayName,
            IsAnonymous = item.IsAnonymous,
            QueuedAt = item.QueuedAt,
            WaitingSeconds = item.WaitingSeconds,
            IsAwaitingWarning = item.IsAwaitingWarning
        };
    }

    protected virtual async Task<LiveChatSessionDto> MapToDetailDtoAsync(LiveChatSessionProfile profile)
    {
        var audits = await _auditRepository.GetBySessionAsync(profile.Id);
        string? workspaceDisplayName = null;
        if (profile.AiWorkspaceId is Guid workspaceId && workspaceId != Guid.Empty)
        {
            var runtime = await _workspaceRuntimeResolver.TryResolveAsync(workspaceId);
            workspaceDisplayName = runtime?.WorkspaceName;
        }

        Guid? contactId = null;
        string? contactPhone = null;
        string? contactFirstName = null;
        string? contactSurname = null;
        var contactIsOnboarded = false;
        string? visitorLanguage = null;
        Guid? formRecordId = null;
        var intakeAnswers = new List<LiveChatIntakeAnswerDto>();

        try
        {
            var transcript = await _chatIntegration.ExportTranscriptAsync(profile.ChatSessionId, includeInternal: false);
            formRecordId = transcript.Session?.FormRecordId;
            var extras = transcript.Session?.ExtraProperties;
            if (extras != null)
            {
                if (extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.ContactIdKey, out var idRaw) &&
                    idRaw != null &&
                    Guid.TryParse(idRaw.ToString(), out var parsedContactId))
                {
                    contactId = parsedContactId;
                }

                if (extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.PhoneNumberKey, out var phoneRaw))
                {
                    contactPhone = phoneRaw?.ToString();
                }

                if (extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.FirstNameKey, out var firstRaw))
                {
                    contactFirstName = firstRaw?.ToString();
                }

                if (extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.SurnameKey, out var surnameRaw))
                {
                    contactSurname = surnameRaw?.ToString();
                }

                if (extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey, out var languageRaw))
                {
                    visitorLanguage = languageRaw?.ToString();
                }

                if (formRecordId is null &&
                    extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.IntakeFormRecordIdKey, out var recordRaw) &&
                    Guid.TryParse(recordRaw?.ToString(), out var parsedRecordId))
                {
                    formRecordId = parsedRecordId;
                }

                if (extras.TryGetValue(LiveChatHooshvareInvitationContextHelper.IntakeAnswersKey, out var answersRaw))
                {
                    intakeAnswers = ParseIntakeAnswers(answersRaw);
                }
            }

            if (contactId.HasValue)
            {
                var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>();
                if (bridge != null)
                {
                    var contact = await bridge.GetContactAsync(contactId.Value);
                    contactPhone ??= contact.PhoneNumber;
                    contactFirstName ??= contact.FirstName;
                    contactSurname ??= contact.Surname;
                    contactIsOnboarded = contact.IsOnboarded;
                }
            }
        }
        catch
        {
            // Contact enrichment is optional for session detail.
        }

        return new LiveChatSessionDto
        {
            Id = profile.Id,
            TenantId = profile.TenantId,
            ChatSessionId = profile.ChatSessionId,
            InboxId = profile.InboxId,
            ProjectId = profile.ProjectId,
            IsAnonymous = profile.IsAnonymous,
            VisitorDisplayName = profile.VisitorDisplayName,
            ContactId = contactId,
            ContactPhoneNumber = contactPhone,
            ContactFirstName = contactFirstName,
            ContactSurname = contactSurname,
            ContactIsOnboarded = contactIsOnboarded,
            HandoffMode = profile.HandoffMode,
            AssignedOperatorId = profile.AssignedOperatorId,
            AiWorkspaceId = profile.AiWorkspaceId,
            AiWorkspaceDisplayName = workspaceDisplayName,
            LastHandoffAt = profile.LastHandoffAt,
            FirstResponseAt = profile.FirstResponseAt,
            ClosedAt = profile.ClosedAt,
            VisitorRating = profile.VisitorRating,
            VisitorRatingComment = profile.VisitorRatingComment,
            QueuedAt = profile.QueuedAt,
            CreationTime = profile.CreationTime,
            CreatorId = profile.CreatorId,
            LastModificationTime = profile.LastModificationTime,
            LastModifierId = profile.LastModifierId,
            HandoffAudits = audits.Select(MapAuditToDto).ToList(),
            VisitorLanguage = visitorLanguage,
            FormRecordId = formRecordId,
            IntakeAnswers = intakeAnswers
        };
    }

    private static List<LiveChatIntakeAnswerDto> ParseIntakeAnswers(object? raw)
    {
        var json = raw switch
        {
            null => null,
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString(),
            JsonElement element => element.GetRawText(),
            _ => raw.ToString()
        };

        if (string.IsNullOrWhiteSpace(json) || json == "{}")
        {
            return new List<LiveChatIntakeAnswerDto>();
        }

        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, string?>>(json);
            return map?
                .Select(item => new LiveChatIntakeAnswerDto
                {
                    FieldKey = item.Key,
                    Value = item.Value
                })
                .ToList() ?? new List<LiveChatIntakeAnswerDto>();
        }
        catch (JsonException)
        {
            return new List<LiveChatIntakeAnswerDto>();
        }
    }

    protected virtual LiveChatSessionListDto MapToListDto(LiveChatSessionProfile profile)
    {
        return new LiveChatSessionListDto
        {
            Id = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            InboxId = profile.InboxId,
            ProjectId = profile.ProjectId,
            VisitorDisplayName = profile.VisitorDisplayName,
            IsAnonymous = profile.IsAnonymous,
            HandoffMode = profile.HandoffMode,
            AssignedOperatorId = profile.AssignedOperatorId,
            QueuedAt = profile.QueuedAt,
            FirstResponseAt = profile.FirstResponseAt,
            ClosedAt = profile.ClosedAt,
            VisitorRating = profile.VisitorRating,
            VisitorRatingComment = profile.VisitorRatingComment,
            CreationTime = profile.CreationTime
        };
    }

    protected virtual LiveChatHandoffAuditDto MapAuditToDto(LiveChatHandoffAudit audit)
    {
        var dto = new LiveChatHandoffAuditDto
        {
            Id = audit.Id,
            TenantId = audit.TenantId,
            SessionProfileId = audit.SessionProfileId,
            FromMode = audit.FromMode,
            ToMode = audit.ToMode,
            Reason = audit.Reason,
            ActorUserId = audit.ActorUserId,
            OccurredAt = audit.OccurredAt
        };

        foreach (var extraProperty in audit.ExtraProperties)
        {
            dto.ExtraProperties[extraProperty.Key] = extraProperty.Value;
        }

        return dto;
    }
}
