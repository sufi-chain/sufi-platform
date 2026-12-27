using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Durable proof that a finance event's ticket effect committed.
/// The row is inserted in the same database transaction as the ticket update.
/// A rolled-back transaction removes the row, so a retry can apply the effect.
/// </summary>
public class TicketFinanceEventReceipt : Entity<Guid>, IMultiTenant
{
    public const string ConsumerName = "HelpDesk.Ticketing.InvoicePayment";

    public Guid? TenantId { get; private set; }

    /// <summary>
    /// Non-null uniqueness scope. Host events use <see cref="Guid.Empty"/> because SQL Server
    /// and SQLite both allow repeated nulls in a unique index.
    /// </summary>
    public Guid TenantScope { get; private set; }

    public Guid EventId { get; private set; }

    public string Consumer { get; private set; } = string.Empty;

    protected TicketFinanceEventReceipt()
    {
    }

    public TicketFinanceEventReceipt(Guid id, Guid? tenantId, Guid eventId, string consumer)
        : base(id)
    {
        TenantId = tenantId;
        TenantScope = tenantId ?? Guid.Empty;
        EventId = eventId;
        Consumer = consumer;
    }
}
