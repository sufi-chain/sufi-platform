using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

[Authorize(LiveChatPermissions.Sessions.Manage)]
public class LiveChatVisitorOnboardingAppService : SufiApplicationService, ILiveChatVisitorOnboardingAppService
{
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ILiveChatInboxConfigRepository _inboxRepository;
    private readonly ILiveChatChatIntegration _chatIntegration;

    public LiveChatVisitorOnboardingAppService(
        ILiveChatSessionProfileRepository sessionRepository,
        ILiveChatInboxConfigRepository inboxRepository,
        ILiveChatChatIntegration chatIntegration)
    {
        _sessionRepository = sessionRepository;
        _inboxRepository = inboxRepository;
        _chatIntegration = chatIntegration;
    }

    public virtual async Task<LiveChatCrmInvitationContextDto?> GetSessionContactAsync(Guid sessionProfileId)
    {
        var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>()
                     ?? throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);

        var profile = await _sessionRepository.GetAsync(sessionProfileId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);
        var contactId = await ResolveContactIdFromProfileAsync(profile);
        if (!contactId.HasValue)
        {
            return null;
        }

        return await bridge.GetContactAsync(contactId.Value);
    }

    public virtual async Task SendInvitationAsync(Guid sessionProfileId)
    {
        var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>()
                     ?? throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);

        var profile = await _sessionRepository.GetAsync(sessionProfileId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);
        var contactId = await ResolveContactIdFromProfileAsync(profile)
                        ?? throw new BusinessException(LiveChatErrorCodes.ContactNotFound);

        var inbox = await _inboxRepository.GetAsync(profile.InboxId);
        await bridge.SendInvitationForContactAsync(contactId, inbox.EmbedToken);
    }

    public virtual async Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(
        CreateLiveChatSessionUserInput input)
    {
        var bridge = LazyServiceProvider.LazyGetService<ILiveChatCrmInvitationBridgeAppService>()
                     ?? throw new BusinessException(LiveChatErrorCodes.CrmBridgeUnavailable);

        var profile = await _sessionRepository.GetAsync(input.SessionProfileId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);
        var contactId = await ResolveContactIdFromProfileAsync(profile)
                        ?? throw new BusinessException(LiveChatErrorCodes.ContactNotFound);

        return await bridge.CreateUserAndSendCredentialsAsync(new CreateLiveChatVisitorUserInput
        {
            ContactId = contactId,
            UserName = input.UserName
        });
    }

    protected virtual async Task<Guid?> ResolveContactIdFromProfileAsync(LiveChatSessionProfile profile)
    {
        var transcript = await _chatIntegration.ExportTranscriptAsync(profile.ChatSessionId, includeInternal: true);
        return TryReadContactId(transcript.Session);
    }

    protected virtual Guid? TryReadContactId(ChatSessionDto? session)
    {
        if (session?.ExtraProperties == null)
        {
            return null;
        }

        if (session.ExtraProperties.TryGetValue(LiveChatHooshvareInvitationContextHelper.ContactIdKey, out var raw) &&
            raw != null &&
            Guid.TryParse(raw.ToString(), out var contactId) &&
            contactId != Guid.Empty)
        {
            return contactId;
        }

        return null;
    }
}
