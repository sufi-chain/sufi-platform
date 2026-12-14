using SufiChain.SufiPlatform.SufiCom.Configuration;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Pure (no I/O) evaluator that decides whether an outbound Telegram send is allowed under the
/// configured per-connection rules. The application-layer <c>TelegramRateLimiter</c> reads the
/// current counters from <c>IDistributedCache</c> + the daily <see cref="TelegramConnectionRateLimit"/>
/// row, then delegates the decision here. Keeping it pure makes the rules unit-testable without
/// caches or databases and respects the Domain layer's no-infrastructure rule.
/// </summary>
public static class TelegramRateLimitRuleEngine
{
    /// <summary>
    /// Evaluates the rate-limit rules against the observed state.
    /// </summary>
    /// <param name="options">Throttling configuration.</param>
    /// <param name="connection">The owning connection (used for FloodWait / SpamRestricted / age).</param>
    /// <param name="isFirstContact">True when this send is a cold first contact for the thread.</param>
    /// <param name="lastSendAtUtc">Timestamp of the previous send to this thread (null = first send to thread).</param>
    /// <param name="nowUtc">Observed UTC now.</param>
    /// <param name="firstContactSentToday">Current daily first-contact counter value.</param>
    /// <param name="connectionAgeDays">Age of the connection in days (used to pick the cap).</param>
    /// <param name="recentSendCount">Number of sends observed inside the current burst window.</param>
    /// <param name="burstWindowStartedAtUtc">When the current burst window started (null = window not open).</param>
    public static TelegramRateLimitDecision Evaluate(
        TelegramRateLimitOptions options,
        TelegramConnection connection,
        bool isFirstContact,
        DateTime? lastSendAtUtc,
        DateTime nowUtc,
        int firstContactSentToday,
        int connectionAgeDays,
        int recentSendCount,
        DateTime? burstWindowStartedAtUtc)
    {
        // FloodWait: hard block until the window clears.
        if (connection.FloodWaitUntil.HasValue && connection.FloodWaitUntil.Value > nowUtc)
        {
            var retry = (int)Math.Ceiling((connection.FloodWaitUntil.Value - nowUtc).TotalSeconds);
            return TelegramRateLimitDecision.Deny(SufiComDomainErrorCodes.TelegramRateLimited, Math.Max(1, retry));
        }

        // PeerFlood: cold contacts are blocked entirely until manually cleared. Replies to existing
        // threads are still allowed so support can continue active conversations.
        if (connection.SpamRestricted && isFirstContact)
        {
            return TelegramRateLimitDecision.Deny(SufiComDomainErrorCodes.TelegramSpamRestricted);
        }

        // Per-chat send interval.
        if (options.PerChatIntervalMs > 0 && lastSendAtUtc.HasValue)
        {
            var elapsedMs = (nowUtc - lastSendAtUtc.Value).TotalMilliseconds;
            if (elapsedMs < options.PerChatIntervalMs)
            {
                var retry = (int)Math.Ceiling((options.PerChatIntervalMs - elapsedMs) / 1000.0);
                return TelegramRateLimitDecision.Deny(
                    SufiComDomainErrorCodes.TelegramRateLimited,
                    Math.Max(1, retry));
            }
        }

        // Burst protection: too many sends in the sliding window pauses the connection.
        if (options.BurstCount > 0 && options.BurstWindowSeconds > 0)
        {
            var inWindow = burstWindowStartedAtUtc.HasValue
                && (nowUtc - burstWindowStartedAtUtc.Value).TotalSeconds <= options.BurstWindowSeconds;
            if (inWindow && recentSendCount >= options.BurstCount)
            {
                return TelegramRateLimitDecision.Deny(
                    SufiComDomainErrorCodes.TelegramBurstPaused,
                    options.BurstPauseSeconds);
            }
        }

        // First-contact daily cap (cold contacts only).
        if (isFirstContact)
        {
            var cap = connectionAgeDays >= options.EstablishedConnectionAgeDays
                ? options.FirstContactDailyCapEstablished
                : options.FirstContactDailyCapNew;
            if (cap > 0 && firstContactSentToday >= cap)
            {
                return TelegramRateLimitDecision.Deny(SufiComDomainErrorCodes.TelegramFirstContactCapReached);
            }
        }

        return TelegramRateLimitDecision.Allow();
    }
}
