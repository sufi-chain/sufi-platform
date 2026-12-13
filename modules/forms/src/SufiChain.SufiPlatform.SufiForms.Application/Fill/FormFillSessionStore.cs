using System.Globalization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiForms.Settings;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiForms.Fill;

public class FormFillSession
{
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    public string FormKey { get; set; } = string.Empty;

    public string Status { get; set; } = FormFillStatus.Filling;

    public Dictionary<string, string?> Values { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> Invalid { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string? PendingQuestion { get; set; }

    public string? PendingFieldName { get; set; }

    public List<FormQuickReplyDto> PendingReplies { get; set; } = new();

    public bool PendingAllowsCustom { get; set; }

    public string? IdempotencyKey { get; set; }

    public Guid? SubmissionId { get; set; }
}

public interface IFormFillSessionStore
{
    Task<FormFillSession?> FindAsync(Guid? tenantId, Guid sessionId, CancellationToken cancellationToken = default);

    Task SaveAsync(FormFillSession session, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid? tenantId, Guid sessionId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Serializable copy of a fill session. Dictionaries are restored as ordinal-ignore-case on read.
/// </summary>
public class FormFillSessionCacheItem
{
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    public string FormKey { get; set; } = string.Empty;

    public string Status { get; set; } = FormFillStatus.Filling;

    public Dictionary<string, string?> Values { get; set; } = new();

    public Dictionary<string, string> Invalid { get; set; } = new();

    public string? PendingQuestion { get; set; }

    public string? PendingFieldName { get; set; }

    public List<FormQuickReplyDto> PendingReplies { get; set; } = new();

    public bool PendingAllowsCustom { get; set; }

    public string? IdempotencyKey { get; set; }

    public Guid? SubmissionId { get; set; }

    public static FormFillSessionCacheItem FromSession(FormFillSession session)
    {
        return new FormFillSessionCacheItem
        {
            Id = session.Id,
            TenantId = session.TenantId,
            FormKey = session.FormKey,
            Status = session.Status,
            Values = new Dictionary<string, string?>(session.Values, StringComparer.Ordinal),
            Invalid = new Dictionary<string, string>(session.Invalid, StringComparer.Ordinal),
            PendingQuestion = session.PendingQuestion,
            PendingFieldName = session.PendingFieldName,
            PendingReplies = session.PendingReplies
                .Select(reply => new FormQuickReplyDto { Value = reply.Value, Label = reply.Label })
                .ToList(),
            PendingAllowsCustom = session.PendingAllowsCustom,
            IdempotencyKey = session.IdempotencyKey,
            SubmissionId = session.SubmissionId
        };
    }

    public FormFillSession ToSession()
    {
        return new FormFillSession
        {
            Id = Id,
            TenantId = TenantId,
            FormKey = FormKey,
            Status = Status,
            Values = new Dictionary<string, string?>(Values, StringComparer.OrdinalIgnoreCase),
            Invalid = new Dictionary<string, string>(Invalid, StringComparer.OrdinalIgnoreCase),
            PendingQuestion = PendingQuestion,
            PendingFieldName = PendingFieldName,
            PendingReplies = PendingReplies
                .Select(reply => new FormQuickReplyDto { Value = reply.Value, Label = reply.Label })
                .ToList(),
            PendingAllowsCustom = PendingAllowsCustom,
            IdempotencyKey = IdempotencyKey,
            SubmissionId = SubmissionId
        };
    }
}

/// <summary>
/// Idle timeout for agent fill sessions. A positive <see cref="IdleTimeout"/> overrides the tenant setting.
/// Leave it unset to use <see cref="SufiFormsSettings.AgentFillSessionIdleTimeout"/>.
/// </summary>
public class FormFillSessionCacheOptions
{
    public const string SectionName = "SufiForms:AgentFill";

    public TimeSpan? IdleTimeout { get; set; }
}

/// <summary>
/// Shared fill sessions. Idle entries expire by sliding window. Submit and cancel remove the entry.
/// The duration comes from options or the tenant setting. This store does not invent a timeout.
/// </summary>
public class DistributedFormFillSessionStore : IFormFillSessionStore, ITransientDependency
{
    private readonly IDistributedCache<FormFillSessionCacheItem> _cache;
    private readonly IOptions<FormFillSessionCacheOptions> _options;
    private readonly ISettingProvider _settings;

    public DistributedFormFillSessionStore(
        IDistributedCache<FormFillSessionCacheItem> cache,
        IOptions<FormFillSessionCacheOptions> options,
        ISettingProvider settings)
    {
        _cache = cache;
        _options = options;
        _settings = settings;
    }

    public async Task<FormFillSession?> FindAsync(Guid? tenantId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var key = Key(tenantId, sessionId);
        var item = await _cache.GetAsync(key, considerUow: false, token: cancellationToken);
        if (item == null)
        {
            return null;
        }

        await _cache.SetAsync(key, item, await EntryOptionsAsync(), considerUow: false, token: cancellationToken);
        return item.ToSession();
    }

    public async Task SaveAsync(FormFillSession session, CancellationToken cancellationToken = default)
    {
        await _cache.SetAsync(
            Key(session.TenantId, session.Id),
            FormFillSessionCacheItem.FromSession(session),
            await EntryOptionsAsync(),
            considerUow: false,
            token: cancellationToken);
    }

    public Task RemoveAsync(Guid? tenantId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        return _cache.RemoveAsync(Key(tenantId, sessionId), considerUow: false, token: cancellationToken);
    }

    private async Task<DistributedCacheEntryOptions> EntryOptionsAsync()
    {
        return new DistributedCacheEntryOptions
        {
            SlidingExpiration = await ResolveIdleAsync()
        };
    }

    private async Task<TimeSpan> ResolveIdleAsync()
    {
        var configured = _options.Value.IdleTimeout;
        if (configured.HasValue)
        {
            if (configured.Value <= TimeSpan.Zero)
            {
                throw new AbpException(
                    $"{nameof(FormFillSessionCacheOptions.IdleTimeout)} must be a positive duration.");
            }

            return configured.Value;
        }

        var raw = await _settings.GetOrNullAsync(SufiFormsSettings.AgentFillSessionIdleTimeout);
        if (!TimeSpan.TryParse(raw, CultureInfo.InvariantCulture, out var parsed) || parsed <= TimeSpan.Zero)
        {
            throw new AbpException(
                $"Setting '{SufiFormsSettings.AgentFillSessionIdleTimeout}' must be a positive duration.");
        }

        return parsed;
    }

    private static string Key(Guid? tenantId, Guid sessionId)
    {
        return (tenantId?.ToString("N") ?? "host") + ":" + sessionId.ToString("N");
    }
}
