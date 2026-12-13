using SufiChain.SufiPlatform.SufiCom.Configuration;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Per-connection Telegram send throttle. Implemented in the application layer with a hot
/// <c>IDistributedCache</c> layer for per-chat-interval / burst reads and the daily
/// <see cref="TelegramConnectionRateLimit"/> table for audit-grade first-contact totals.
///
/// The Iran-side <c>TelegramUserChannelConnector</c> calls <see cref="CheckAsync"/> before every
/// <c>ITelegramForeignGateway.SendOutboundAsync</c>; on denial the connector returns a typed
/// failure so the dispatcher can surface the reason. The ForeignHost keeps its own FloodWait
/// short-circuit; this limiter is the proactive guard.
/// </summary>
public interface ITelegramRateLimiter
{
    /// <summary>
    /// Evaluates the per-connection rules and, when allowed, atomically records the send.
    /// </summary>
    /// <param name="connection">Owning connection (FloodWait / SpamRestricted / age come from here).</param>
    /// <param name="externalThreadId">Telegram chat id string for the per-chat-interval rule.</param>
    /// <param name="isFirstContact">True when this send is a cold first contact for the thread.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<TelegramRateLimitDecision> CheckAsync(
        TelegramConnection connection,
        string externalThreadId,
        bool isFirstContact,
        CancellationToken cancellationToken = default);
}
