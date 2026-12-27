using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

/// <summary>
/// Decides who may read a visitor transcript or act as that visitor.
/// The chat session id only names the session. It does not prove the caller owns it.
/// </summary>
public class LiveChatVisitorAccessChecker : ITransientDependency
{
    private readonly IChatParticipantRepository _participants;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly IPermissionChecker _permissionChecker;

    public LiveChatVisitorAccessChecker(
        IChatParticipantRepository participants,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IPermissionChecker permissionChecker)
    {
        _participants = participants;
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _permissionChecker = permissionChecker;
    }

    public virtual bool IsSameTenant(LiveChatSessionProfile profile)
    {
        return profile.TenantId == _currentTenant.Id;
    }

    /// <summary>
    /// True when the caller is the visitor bound to this session in the current tenant.
    /// An authenticated visitor is bound by their user id. An anonymous visitor is bound
    /// by the visitor token stored on their chat participant. A chat session id is not a token.
    /// </summary>
    public virtual async Task<bool> IsOwningVisitorAsync(
        LiveChatSessionProfile profile,
        string? visitorToken,
        CancellationToken cancellationToken = default)
    {
        if (!IsSameTenant(profile))
        {
            return false;
        }

        if (_currentUser.Id is Guid userId)
        {
            return await _participants.IsParticipantAsync(
                profile.ChatSessionId,
                userId: userId,
                cancellationToken: cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(visitorToken))
        {
            return false;
        }

        return await _participants.IsParticipantAsync(
            profile.ChatSessionId,
            anonymousVisitorId: visitorToken,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// True for the owning visitor, or for an authenticated agent who holds
    /// <see cref="LiveChatPermissions.ViewTranscripts"/> in the session tenant.
    /// </summary>
    public virtual async Task<bool> CanReadTranscriptAsync(
        LiveChatSessionProfile profile,
        string? visitorToken,
        CancellationToken cancellationToken = default)
    {
        if (!IsSameTenant(profile))
        {
            return false;
        }

        if (_currentUser.Id.HasValue &&
            await _permissionChecker.IsGrantedAsync(LiveChatPermissions.ViewTranscripts))
        {
            return true;
        }

        return await IsOwningVisitorAsync(profile, visitorToken, cancellationToken);
    }
}
