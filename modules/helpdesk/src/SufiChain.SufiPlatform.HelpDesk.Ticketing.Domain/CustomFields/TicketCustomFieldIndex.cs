using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;

/// <summary>
/// Ticketing-side projection of one scalar custom-field value so filters and sorts stay in this database.
/// </summary>
public class TicketCustomFieldIndex : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public Guid? ProjectId { get; protected set; }

    public Guid? IssueTypeId { get; protected set; }

    public Guid FormDefinitionId { get; protected set; }

    public string FieldKey { get; protected set; } = string.Empty;

    public string? TextValue { get; protected set; }

    public decimal? NumericValue { get; protected set; }

    public DateTime? DateValue { get; protected set; }

    public Guid? GuidValue { get; protected set; }

    public int ValueOrdinal { get; protected set; }

    protected TicketCustomFieldIndex()
    {
    }

    public TicketCustomFieldIndex(
        Guid id,
        Guid? tenantId,
        Guid ticketId,
        Guid? projectId,
        Guid? issueTypeId,
        Guid formDefinitionId,
        string fieldKey,
        int valueOrdinal)
    {
        Id = id;
        TenantId = tenantId;
        TicketId = ticketId;
        ProjectId = projectId;
        IssueTypeId = issueTypeId;
        FormDefinitionId = formDefinitionId;
        FieldKey = fieldKey;
        ValueOrdinal = valueOrdinal;
    }

    public virtual TicketCustomFieldIndex SetText(string? value)
    {
        TextValue = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        return this;
    }

    public virtual TicketCustomFieldIndex SetNumeric(decimal? value)
    {
        NumericValue = value;
        return this;
    }

    public virtual TicketCustomFieldIndex SetDate(DateTime? value)
    {
        DateValue = value;
        return this;
    }

    public virtual TicketCustomFieldIndex SetGuid(Guid? value)
    {
        GuidValue = value;
        return this;
    }
}
