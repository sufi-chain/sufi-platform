using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Resolves allow-lists for the public embed check.
/// The embed token and the chat session id are the identifiers. The tenant filter
/// is disabled because this runs on the public pipeline, before tenant resolution,
/// and the token is unguessable.
/// </summary>
public class LiveChatEmbedOriginSource : ILiveChatEmbedOriginSource, ITransientDependency
{
    private readonly ILiveChatInboxConfigRepository _inboxes;
    private readonly ILiveChatSessionProfileRepository _sessions;
    private readonly IDataFilter _dataFilter;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public LiveChatEmbedOriginSource(
        ILiveChatInboxConfigRepository inboxes,
        ILiveChatSessionProfileRepository sessions,
        IDataFilter dataFilter,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _inboxes = inboxes;
        _sessions = sessions;
        _dataFilter = dataFilter;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual async Task<IReadOnlyList<string>?> FindByEmbedTokenAsync(
        string? embedToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(embedToken))
        {
            return null;
        }

        var match = await FindInboxByEmbedTokenAsync(embedToken, cancellationToken);
        return match?.AllowedOrigins;
    }

    public virtual async Task<LiveChatEmbedInboxMatch?> FindInboxByEmbedTokenAsync(
        string? embedToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(embedToken))
        {
            return null;
        }

        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var inbox = await _inboxes.FindByEmbedTokenAsync(embedToken.Trim(), includeDetails: false, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return inbox is null ? null : ToMatch(inbox);
        }
    }

    public virtual async Task<IReadOnlyList<string>?> FindByChatSessionIdAsync(
        Guid chatSessionId,
        CancellationToken cancellationToken = default)
    {
        if (chatSessionId == Guid.Empty)
        {
            return null;
        }

        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var profile = await _sessions.FindByChatSessionIdAsync(chatSessionId, includeDetails: false, cancellationToken);
            if (profile is null)
            {
                await unitOfWork.CompleteAsync(cancellationToken);
                return null;
            }

            var inbox = await _inboxes.FindAsync(profile.InboxId, includeDetails: false, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return inbox is null ? null : CopyOrigins(inbox.AllowedOrigins);
        }
    }

    public virtual async Task<LiveChatEmbedInboxMatch?> FindInboxByChatSessionIdAsync(
        Guid chatSessionId,
        CancellationToken cancellationToken = default)
    {
        if (chatSessionId == Guid.Empty)
        {
            return null;
        }

        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var profile = await _sessions.FindByChatSessionIdAsync(chatSessionId, includeDetails: false, cancellationToken);
            if (profile is null)
            {
                await unitOfWork.CompleteAsync(cancellationToken);
                return null;
            }

            var inbox = await _inboxes.FindAsync(profile.InboxId, includeDetails: false, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return inbox is null ? null : ToMatch(inbox);
        }
    }

    private static LiveChatEmbedInboxMatch ToMatch(LiveChatInboxConfig inbox)
        => new()
        {
            TenantId = inbox.TenantId,
            AllowedOrigins = CopyOrigins(inbox.AllowedOrigins)
        };

    private static IReadOnlyList<string> CopyOrigins(IEnumerable<string>? origins)
        => origins?.ToList() ?? new List<string>();
}
