using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Webhooks;

/// <summary>
/// Outgoing webhook endpoint notified on page publish, unpublish and delete. Payloads are signed with HMAC-SHA256.
/// </summary>
public class CmsWebhookSubscription : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public string Url { get; protected set; } = string.Empty;

    /// <summary>Comma-separated event names from <see cref="CmsWebhookEvents"/>.</summary>
    public string Events { get; protected set; } = string.Empty;

    /// <summary>Signing secret, encrypted with the platform string encryption service.</summary>
    public string SecretEncrypted { get; protected set; } = string.Empty;
    public bool IsActive { get; protected set; }
    public string? LastStatus { get; protected set; }
    public DateTime? LastDeliveredAt { get; protected set; }
    public int FailureCount { get; protected set; }

    protected CmsWebhookSubscription() { }

    public CmsWebhookSubscription(Guid id, string name, string url, IEnumerable<string> events, string secretEncrypted, Guid? tenantId = null)
        : base(id)
    {
        TenantId = tenantId;
        Update(name, url, events, true);
        SetSecret(secretEncrypted);
    }

    public virtual void Update(string name, string url, IEnumerable<string> events, bool isActive)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), CMSConsts.MaxNameLength);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new BusinessException(CMSErrorCodes.WebhookUrlInvalid).WithData("Url", url);
        }

        Url = Check.Length(url, nameof(url), CMSConsts.MaxUrlLength)!;
        Events = Check.Length(
            string.Join(",", events.Where(e => CmsWebhookEvents.All.Contains(e)).Distinct()),
            nameof(events),
            CMSConsts.MaxWebhookEventsLength)!;
        if (isActive && !IsActive)
        {
            FailureCount = 0;
        }

        IsActive = isActive;
    }

    public virtual void SetSecret(string secretEncrypted)
    {
        SecretEncrypted = Check.NotNullOrWhiteSpace(secretEncrypted, nameof(secretEncrypted), CMSConsts.MaxWebhookSecretLength);
    }

    public virtual bool Handles(string eventName)
    {
        return IsActive && Events.Split(',').Contains(eventName, StringComparer.OrdinalIgnoreCase);
    }

    public virtual void RecordSuccess(string status, DateTime now)
    {
        LastStatus = Check.Length(status, nameof(status), CMSConsts.MaxWebhookStatusLength);
        LastDeliveredAt = now;
        FailureCount = 0;
    }

    public virtual void RecordFailure(string status, DateTime now, int maxFailures)
    {
        LastStatus = Check.Length(status, nameof(status), CMSConsts.MaxWebhookStatusLength);
        LastDeliveredAt = now;
        FailureCount++;
        if (FailureCount >= maxFailures)
        {
            IsActive = false;
        }
    }
}
