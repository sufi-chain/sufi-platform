using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;

/// <summary>
/// Finance-owned durable consumer receipt.
/// ABP's transport Inbox identifies a delivered message; this record identifies
/// the processing of that message by one bounded-context consumer.
/// </summary>
public sealed class EventInboxReceiptRecord : Entity<Guid>, IMultiTenant
{
    public Guid EventId { get; private set; }
    public Guid? TenantId { get; private set; }
    public string Consumer { get; private set; } = string.Empty;
    public EventProcessingStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? ProcessingStartedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public DateTime? LastFailedAt { get; set; }
    public string? LastError { get; set; }
    public string? CorrelationId { get; private set; }
    public string? CausationId { get; private set; }
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");

    private EventInboxReceiptRecord()
    {
    }

    public EventInboxReceiptRecord(
        Guid id,
        Guid eventId,
        Guid? tenantId,
        string consumer,
        string? correlationId,
        string? causationId)
        : base(id)
    {
        EventId = eventId;
        TenantId = tenantId;
        Consumer = consumer;
        CorrelationId = correlationId;
        CausationId = causationId;
        Status = EventProcessingStatus.Received;
    }

    public void BeginProcessing(DateTime startedAt)
    {
        Status = EventProcessingStatus.Processing;
        AttemptCount++;
        ProcessingStartedAt = startedAt;
        NextAttemptAt = null;
        LastError = null;
        ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    public EventInboxReceipt ToReceipt() => new()
    {
        EventId = EventId,
        TenantId = TenantId,
        Consumer = Consumer,
        Status = Status,
        AttemptCount = AttemptCount,
        NextAttemptAt = NextAttemptAt,
        ProcessedAt = ProcessedAt,
        LastFailedAt = LastFailedAt,
        LastError = LastError,
        CorrelationId = CorrelationId,
        CausationId = CausationId
    };
}
