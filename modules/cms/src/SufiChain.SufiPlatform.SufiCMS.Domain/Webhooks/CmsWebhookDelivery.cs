using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Webhooks;

/// <summary>
/// Delivery log entry for one webhook attempt.
/// </summary>
public class CmsWebhookDelivery : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid SubscriptionId { get; protected set; }
    public string Event { get; protected set; } = string.Empty;
    public int Attempt { get; protected set; }
    public int? StatusCode { get; protected set; }
    public bool Succeeded { get; protected set; }
    public string? Error { get; protected set; }
    public long DurationMs { get; protected set; }

    protected CmsWebhookDelivery() { }

    public CmsWebhookDelivery(
        Guid id,
        Guid subscriptionId,
        string eventName,
        int attempt,
        int? statusCode,
        bool succeeded,
        string? error,
        long durationMs,
        Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        SubscriptionId = subscriptionId;
        Event = Check.NotNullOrWhiteSpace(eventName, nameof(eventName), CMSConsts.MaxKeyLength);
        Attempt = attempt;
        StatusCode = statusCode;
        Succeeded = succeeded;
        Error = Check.Length(error, nameof(error), CMSConsts.MaxDescriptionLength);
        DurationMs = durationMs;
    }
}
