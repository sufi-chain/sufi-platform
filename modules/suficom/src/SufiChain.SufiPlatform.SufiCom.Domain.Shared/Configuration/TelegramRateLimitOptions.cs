namespace SufiChain.SufiPlatform.SufiCom.Configuration;

/// <summary>
/// Per-connection Telegram send throttling configuration, bound from
/// <c>SufiCom:Telegram:RateLimits</c>. All rules are best-effort heuristics on top of
/// Telegram's opaque server-side limits; they protect a single connection from tripping
/// FloodWait / PeerFlood and isolate connections from each other.
/// </summary>
public class TelegramRateLimitOptions
{
    public const string SectionName = "SufiCom:Telegram:RateLimits";

    /// <summary>
    /// Minimum gap between two outbound sends to the same external thread (chat), in milliseconds.
    /// Default 1000ms (≥1s). Zero disables the per-chat interval rule.
    /// </summary>
    public int PerChatIntervalMs { get; set; } = 1000;

    /// <summary>
    /// Daily cap on first-contact (cold) sends for connections younger than
    /// <see cref="EstablishedConnectionAgeDays"/>. Default 10/day. Zero disables the cap.
    /// </summary>
    public int FirstContactDailyCapNew { get; set; } = 10;

    /// <summary>
    /// Daily cap on first-contact (cold) sends for established connections. Default 30/day.
    /// Zero disables the cap.
    /// </summary>
    public int FirstContactDailyCapEstablished { get; set; } = 30;

    /// <summary>
    /// Age in days after which a connection is considered "established" and uses
    /// <see cref="FirstContactDailyCapEstablished"/> instead of the stricter new-connection cap.
    /// </summary>
    public int EstablishedConnectionAgeDays { get; set; } = 7;

    /// <summary>
    /// Burst threshold: more than this many sends within <see cref="BurstWindowSeconds"/> triggers
    /// a burst pause. Zero disables burst protection.
    /// </summary>
    public int BurstCount { get; set; } = 20;

    /// <summary>
    /// Burst window in seconds. When a burst pause triggers, the connection is paused for
    /// <see cref="BurstPauseSeconds"/>.
    /// </summary>
    public int BurstWindowSeconds { get; set; } = 60;

    /// <summary>
    /// Pause duration (seconds) applied when the burst threshold is exceeded.
    /// </summary>
    public int BurstPauseSeconds { get; set; } = 30;
}

/// <summary>
/// Outcome of a <see cref="TelegramRateLimitDecision"/> evaluation. Pure data — no I/O.
/// </summary>
public sealed class TelegramRateLimitDecision
{
    public bool Allowed { get; init; }

    /// <summary>Reason code (one of <see cref="SufiComDomainErrorCodes"/> Telegram* constants) when denied.</summary>
    public string? Reason { get; init; }

    /// <summary>Non-negative retry-after in seconds when denied; null when allowed or unknown.</summary>
    public int? RetryAfterSeconds { get; init; }

    public static TelegramRateLimitDecision Allow() => new() { Allowed = true };

    public static TelegramRateLimitDecision Deny(string reason, int? retryAfterSeconds = null) => new()
    {
        Allowed = false,
        Reason = reason,
        RetryAfterSeconds = retryAfterSeconds
    };
}
