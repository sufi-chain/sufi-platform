using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Application.Connections;

/// <summary>
/// Application-layer <see cref="ITelegramRateLimiter"/>. Per-chat send interval and burst reads
/// come from a hot <see cref="IDistributedCache"/> layer; daily first-contact totals persist to
/// the <see cref="TelegramConnectionRateLimit"/> table for audit. The pure decision is delegated
/// to <see cref="TelegramRateLimitRuleEngine"/> so the rules stay unit-testable.
/// </summary>
public class TelegramRateLimiter : ITelegramRateLimiter, ITransientDependency
{
    private readonly IDistributedCache _cache;
    private readonly ITelegramConnectionRateLimitRepository _dailyRepository;
    private readonly IOptions<TelegramRateLimitOptions> _options;

    public TelegramRateLimiter(
        IDistributedCache cache,
        ITelegramConnectionRateLimitRepository dailyRepository,
        IOptions<TelegramRateLimitOptions> options,
        IFeatureChecker featureChecker)
    {
        _cache = cache;
        _dailyRepository = dailyRepository;
        _options = options;
        FeatureChecker = featureChecker;
    }

    protected IFeatureChecker FeatureChecker { get; }

    public virtual async Task<TelegramRateLimitDecision> CheckAsync(
        TelegramConnection connection,
        string externalThreadId,
        bool isFirstContact,
        CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var nowUtc = DateTime.UtcNow;

        // Strict first-contact mode (Phase 6 feature): every outbound counts against the daily
        // first-contact cap, regardless of whether the dispatcher flagged it as a cold contact.
        if (await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.TelegramStrictFirstContact))
        {
            isFirstContact = true;
        }

        var lastSendAtUtc = await ReadLastSendAtAsync(connection.Id, externalThreadId);
        var burst = await ReadBurstAsync(connection.Id);
        var daily = await _dailyRepository.GetOrCreateForDateAsync(connection.Id, nowUtc, cancellationToken);

        var connectionAgeDays = Math.Max(0, (int)(nowUtc - connection.CreationTime).TotalDays);

        var decision = TelegramRateLimitRuleEngine.Evaluate(
            options: options,
            connection: connection,
            isFirstContact: isFirstContact,
            lastSendAtUtc: lastSendAtUtc,
            nowUtc: nowUtc,
            firstContactSentToday: daily.FirstContactSent,
            connectionAgeDays: connectionAgeDays,
            recentSendCount: burst.Count,
            burstWindowStartedAtUtc: burst.WindowStartedAt);

        if (!decision.Allowed)
        {
            return decision;
        }

        // Record the send atomically: increment the daily aggregate, then refresh the hot cache.
        daily.RecordSend(isFirstContact, nowUtc);
        await _dailyRepository.UpdateAsync(daily, autoSave: true, cancellationToken: cancellationToken);

        await WriteLastSendAtAsync(connection.Id, externalThreadId, nowUtc);
        await IncrementBurstAsync(connection.Id, options, nowUtc);

        return decision;
    }

    private static string LastSendKey(Guid connectionId, string externalThreadId) =>
        $"tg:sendinterval:{connectionId:N}:{externalThreadId}";

    private static string BurstKey(Guid connectionId) => $"tg:burst:{connectionId:N}";

    private async Task<DateTime?> ReadLastSendAtAsync(Guid connectionId, string externalThreadId)
    {
        var raw = await _cache.GetStringAsync(LastSendKey(connectionId, externalThreadId));
        return raw != null && DateTime.TryParse(raw, null, System.Globalization.DateTimeStyles.RoundtripKind, out var ts)
            ? ts.ToUniversalTime()
            : null;
    }

    private Task WriteLastSendAtAsync(Guid connectionId, string externalThreadId, DateTime nowUtc)
    {
        return _cache.SetStringAsync(
            LastSendKey(connectionId, externalThreadId),
            nowUtc.ToString("O"),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2)
            });
    }

    private async Task<(int Count, DateTime? WindowStartedAt)> ReadBurstAsync(Guid connectionId)
    {
        var raw = await _cache.GetStringAsync(BurstKey(connectionId));
        if (string.IsNullOrEmpty(raw))
        {
            return (0, null);
        }

        var parts = raw.Split('|');
        if (parts.Length == 2 && int.TryParse(parts[0], out var count) && DateTime.TryParse(parts[1], null, System.Globalization.DateTimeStyles.RoundtripKind, out var started))
        {
            return (count, started.ToUniversalTime());
        }

        return (0, null);
    }

    private async Task IncrementBurstAsync(Guid connectionId, TelegramRateLimitOptions options, DateTime nowUtc)
    {
        var windowSeconds = options.BurstWindowSeconds > 0 ? options.BurstWindowSeconds : 60;
        var (current, started) = await ReadBurstAsync(connectionId);
        DateTime windowStart;
        int next;
        if (started.HasValue && (nowUtc - started.Value).TotalSeconds <= windowSeconds)
        {
            windowStart = started.Value;
            next = current + 1;
        }
        else
        {
            windowStart = nowUtc;
            next = 1;
        }

        await _cache.SetStringAsync(
            BurstKey(connectionId),
            $"{next}|{windowStart:O}",
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(windowSeconds * 2 + 60)
            });
    }
}
