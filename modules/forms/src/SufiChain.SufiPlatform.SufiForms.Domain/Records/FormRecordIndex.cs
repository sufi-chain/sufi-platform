using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Internal projection entity maintained in the same UoW as <see cref="FormRecord"/> writes.
/// One row per indexable field per record; enables Query DSL filtering and sorting without
/// scanning the full ValuesJson document.
/// 
/// This entity is NOT exposed as a public aggregate — no AppService, no public repository.
/// </summary>
public class FormRecordIndex : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid FormRecordId { get; protected set; }

    /// <summary>Denormalized form key for query partitioning.</summary>
    public virtual string FormKey { get; protected set; } = null!;

    /// <summary>The <see cref="Records.FormRecord.SchemaVersion"/> at the time of write.</summary>
    public virtual int SchemaVersion { get; protected set; }

    /// <summary>The FormField.Name (indexable field only).</summary>
    public virtual string FieldName { get; protected set; } = null!;

    /// <summary>Scalar text representation for string / choice / email / code fields.</summary>
    public virtual string? TextValue { get; protected set; }

    /// <summary>Numeric representation for integer, decimal, boolean, rating, progress, percentage, year, slider.</summary>
    public virtual double? NumericValue { get; protected set; }

    /// <summary>UTC datetime representation for date/datetime/time fields.</summary>
    public virtual DateTime? DateTimeValue { get; protected set; }

    /// <summary>Guid representation for lookup and tag-link fields.</summary>
    public virtual Guid? GuidValue { get; protected set; }

    protected FormRecordIndex() { }

    public FormRecordIndex(
        Guid id,
        Guid? tenantId,
        Guid formRecordId,
        string formKey,
        int schemaVersion,
        string fieldName)
    {
        Id = id;
        TenantId = tenantId;
        FormRecordId = formRecordId;
        FormKey = formKey;
        SchemaVersion = schemaVersion;
        FieldName = fieldName;
    }

    public virtual FormRecordIndex SetTextValue(string? value)
    {
        TextValue = value;
        return this;
    }

    public virtual FormRecordIndex SetNumericValue(double? value)
    {
        NumericValue = value;
        return this;
    }

    public virtual FormRecordIndex SetDateTimeValue(DateTime? value)
    {
        DateTimeValue = value;
        return this;
    }

    public virtual FormRecordIndex SetGuidValue(Guid? value)
    {
        GuidValue = value;
        return this;
    }
}
