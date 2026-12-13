namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Loads an inbox allow-list for <see cref="LiveChatEmbedOriginPolicy"/>.
/// Null means the token or session is unknown. An empty list is a known inbox
/// with no third-party origins (host only).
/// </summary>
public interface ILiveChatEmbedOriginSource
{
    Task<IReadOnlyList<string>?> FindByEmbedTokenAsync(string? embedToken, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>?> FindByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default);

    Task<LiveChatEmbedInboxMatch?> FindInboxByEmbedTokenAsync(string? embedToken, CancellationToken cancellationToken = default);

    Task<LiveChatEmbedInboxMatch?> FindInboxByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Inbox located by an embed token or a chat session. Null means the identifier is unknown.
/// </summary>
public sealed class LiveChatEmbedInboxMatch
{
    public Guid? TenantId { get; init; }

    public IReadOnlyList<string> AllowedOrigins { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Public-host and tenant public origins that may frame the console visitor page.
/// Implementations must return exact HTTP(S) origins. A wildcard is ignored.
/// </summary>
public interface ILiveChatPublicFrameOriginSource
{
    /// <summary>
    /// Verified hosts of one tenant. Null is the host side and returns no other tenant's domains.
    /// </summary>
    Task<IReadOnlyList<string>> GetOriginsAsync(Guid? tenantId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Embedding site captured for this request or circuit. The origin is never taken from the query string.
/// </summary>
public interface ILiveChatEmbeddingSite
{
    bool IsCaptured { get; }

    string? Origin { get; }

    string? RequestHostOrigin { get; }

    string? ConsoleHostOrigin { get; }
}
