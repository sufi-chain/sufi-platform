using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

[ExposeServices(typeof(IChatRealtimeAccessChecker))]
public class ChatRealtimeAccessChecker : IChatRealtimeAccessChecker, ITransientDependency
{
    protected IChatSessionRepository SessionRepository { get; }
    protected IChatParticipantRepository ParticipantRepository { get; }
    protected IPermissionChecker PermissionChecker { get; }
    protected ICurrentUser CurrentUser { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IIdentityUserIntegrationService UserIntegrationService { get; }

    public ChatRealtimeAccessChecker(
        IChatSessionRepository sessionRepository,
        IChatParticipantRepository participantRepository,
        IPermissionChecker permissionChecker,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IIdentityUserIntegrationService userIntegrationService)
    {
        SessionRepository = sessionRepository;
        ParticipantRepository = participantRepository;
        PermissionChecker = permissionChecker;
        CurrentUser = currentUser;
        CurrentTenant = currentTenant;
        UserIntegrationService = userIntegrationService;
    }

    public virtual async Task<bool> CanJoinSessionAsync(Guid sessionId, string? anonymousVisitorId = null)
    {
        var session = await SessionRepository.FindAsync(sessionId);
        if (session == null)
        {
            return false;
        }

        // The hub may keep the request tenant when the principal has no tenant claim.
        // That must not let a user from another tenant, or the host, join this session
        // by choosing the request host. An authenticated caller has to exist in the
        // session tenant before creator, participant, or operator checks apply.
        if (CurrentUser.Id is Guid userId &&
            !await UserBelongsToSessionTenantAsync(userId, session.TenantId))
        {
            return false;
        }

        if (CurrentUser.Id.HasValue && session.CreatorId == CurrentUser.Id)
        {
            return true;
        }

        if (await CanActAsOperatorAsync())
        {
            return true;
        }

        // Match ChatSessionAppService.EnsureCanAccessSessionAsync so a user who can
        // load the session over HTTP can also subscribe to its realtime group.
        if (CurrentUser.IsAuthenticated &&
            (await PermissionChecker.IsGrantedAsync(ChatPermissions.Sessions.Default) ||
             await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Reply)))
        {
            return true;
        }

        if (CurrentUser.Id.HasValue &&
            await ParticipantRepository.IsParticipantAsync(sessionId, CurrentUser.Id))
        {
            return true;
        }

        // A signed-in user who failed the checks above must not fall through to a
        // visitor token. Anonymous join stays available only when there is no user id.
        if (CurrentUser.Id.HasValue)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(anonymousVisitorId) &&
               await ParticipantRepository.IsParticipantAsync(
                   sessionId,
                   anonymousVisitorId: anonymousVisitorId);
    }

    protected virtual async Task<bool> UserBelongsToSessionTenantAsync(Guid userId, Guid? sessionTenantId)
    {
        using (CurrentTenant.Change(sessionTenantId))
        {
            var user = await UserIntegrationService.FindByIdAsync(userId);
            return user is { IsActive: true } && user.TenantId == sessionTenantId;
        }
    }

    public virtual async Task<bool> CanActAsOperatorAsync()
    {
        // Prefer ICurrentUser (set by ChatHubCurrentPrincipalFilter from Context.User or hub ticket)
        // over raw HubCallerContext.User — Blazor Server loopback connections are often anonymous
        // at the ASP.NET level even when the circuit user is authenticated.
        if (!CurrentUser.IsAuthenticated)
        {
            return false;
        }

        if (await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Operator) ||
            await PermissionChecker.IsGrantedAsync(ChatPermissions.Inbox.Admin) ||
            await PermissionChecker.IsGrantedAsync(ChatPermissions.Sessions.Manage))
        {
            return true;
        }

        // LiveChat operator console is authorized with HelpDesk LiveChat permissions
        // (see LiveChatPermissions.Sessions.View). Chat stays free of a HelpDesk project reference.
        return await PermissionChecker.IsGrantedAsync("SufiHelpDesk.LiveChat.Sessions.View");
    }
}
