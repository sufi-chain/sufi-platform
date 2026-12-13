using SufiChain.SufiPlatform.SufiCom;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Daily send counters for one <see cref="TelegramConnection"/>. One row per (ConnectionId, UTC date).
/// Persisted for audit; the per-chat-interval and burst reads are served hot from
/// <c>IDistributedCache</c> by the application-layer limiter.
///
/// Owned logically by <see cref="TelegramConnection"/> but kept as its own aggregate so daily
/// increments stay cheap and isolated from connection lifecycle changes.
/// </summary>
public class TelegramConnectionRateLimit : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    /// <summary>Owner connection.</summary>
    public virtual Guid ConnectionId { get; protected set; }

    /// <summary>UTC date (midnight) this counter row covers.</summary>
    public virtual DateTime Date { get; protected set; }

    /// <summary>Number of first-contact (cold) sends recorded today.</summary>
    public virtual int FirstContactSent { get; protected set; }

    /// <summary>Total outbound sends recorded today (cold + replies).</summary>
    public virtual int TotalSent { get; protected set; }

    public virtual DateTime? LastSentAt { get; protected set; }

    protected TelegramConnectionRateLimit()
    {
    }

    public TelegramConnectionRateLimit(
        Guid id,
        Guid? tenantId,
        Guid connectionId,
        DateTime date)
        : base(id)
    {
        TenantId = tenantId;
        ConnectionId = connectionId;
        Date = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        FirstContactSent = 0;
        TotalSent = 0;
        LastSentAt = null;
    }

    /// <summary>
    /// Atomically records one send. Returns the post-increment totals so the limiter can make
    /// its decision against the same increment it just applied (single-writer rule per aggregate).
    /// </summary>
    /// <param name="isFirstContact">True when the send is a cold first contact for the thread.</param>
    /// <param name="nowUtc">Observed UTC timestamp (injected for deterministic tests).</param>
    public virtual void RecordSend(bool isFirstContact, DateTime nowUtc)
    {
        TotalSent += 1;
        if (isFirstContact)
        {
            FirstContactSent += 1;
        }

        LastSentAt = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
    }

    /// <summary>
    /// Resets this row for a new day if the persisted <see cref="Date"/> is in the past. Used by
    /// <c>GetOrCreateForDateAsync</c> semantics to keep at most one current row per connection.
    /// Returns true when the row was rolled over.
    /// </summary>
    public virtual bool RollOverIfStale(DateTime todayUtc, Guid rowId)
    {
        if (Date.Date >= todayUtc.Date)
        {
            return false;
        }

        Date = DateTime.SpecifyKind(todayUtc.Date, DateTimeKind.Utc);
        FirstContactSent = 0;
        TotalSent = 0;
        LastSentAt = null;
        Id = rowId;
        return true;
    }
}
