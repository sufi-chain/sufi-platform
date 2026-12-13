using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Child entity of <see cref="FormDefinition"/> (no independent repository).
/// Layout types (Section, Divider, …) do not produce a column in <c>FormRecord.Values</c>.
/// </summary>
public class FormField : Entity<Guid>
{
    /// <summary>Stable code key used as the dictionary key in <c>FormRecord.Values</c>.</summary>
    public virtual string Name { get; protected set; } = null!;

    public virtual FormFieldType FieldType { get; protected set; }

    public virtual string DisplayName { get; protected set; } = null!;

    /// <summary>Optional localization resource key for <see cref="DisplayName"/>.</summary>
    public virtual string? DisplayNameKey { get; protected set; }

    public virtual bool IsRequired { get; protected set; }

    /// <summary>When true, a projection column is maintained for this field enabling Query DSL filtering/sorting.</summary>
    public virtual bool IsIndexable { get; protected set; }

    public virtual int DisplayOrder { get; protected set; }

    /// <summary>Type-specific options serialized as JSON (e.g. MaxLength, pattern, option list).</summary>
    public virtual string? OptionsJson { get; protected set; }

    /// <summary>Show, skip, and next rules. Empty means the field stays visible in display order.</summary>
    public virtual ICollection<FormFieldBranchRule> BranchRules { get; protected set; } = new List<FormFieldBranchRule>();

    protected FormField() { }

    public FormField(
        Guid id,
        string name,
        FormFieldType fieldType,
        string displayName,
        bool isRequired = false,
        bool isIndexable = false,
        int displayOrder = 0)
    {
        Id = id;
        SetName(name);
        FieldType = fieldType;
        SetDisplayName(displayName);
        IsRequired = isRequired;
        IsIndexable = isIndexable && IsIndexableType(fieldType);
        DisplayOrder = displayOrder;
    }

    public virtual FormField SetName(string name)
    {
        Name = name?.Trim() ?? throw new ArgumentNullException(nameof(name));
        return this;
    }

    public virtual FormField SetDisplayName(string displayName)
    {
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        return this;
    }

    public virtual FormField SetDisplayNameKey(string? key)
    {
        DisplayNameKey = key;
        return this;
    }

    public virtual FormField SetRequired(bool isRequired)
    {
        IsRequired = isRequired;
        return this;
    }

    public virtual FormField SetIndexable(bool isIndexable)
    {
        IsIndexable = isIndexable && IsIndexableType(FieldType);
        return this;
    }

    public virtual FormField SetDisplayOrder(int order)
    {
        DisplayOrder = order;
        return this;
    }

    public virtual FormField SetOptionsJson(string? json)
    {
        OptionsJson = json;
        return this;
    }

    public virtual void ReplaceBranchRules(IEnumerable<FormFieldBranchRule> rules, Guid? tenantId)
    {
        // Keep the tracked instance when the id already exists. A second instance
        // with that key makes EF Core reject the save.
        var incoming = rules.ToList();
        var incomingIds = incoming.Select(rule => rule.Id).ToHashSet();
        foreach (var existing in BranchRules.Where(rule => !incomingIds.Contains(rule.Id)).ToList())
        {
            BranchRules.Remove(existing);
        }

        foreach (var rule in incoming)
        {
            var existing = BranchRules.FirstOrDefault(item => item.Id == rule.Id);
            if (existing == null)
            {
                rule.Attach(Id, tenantId);
                BranchRules.Add(rule);
                continue;
            }

            existing.CopyFrom(rule);
            existing.Attach(Id, tenantId);
        }
    }

    internal virtual void AttachBranchRules(Guid? tenantId)
    {
        foreach (var rule in BranchRules)
        {
            rule.Attach(Id, tenantId);
        }
    }

    /// <summary>
    /// Returns <c>true</c> when the field type can produce a scalar projection column.
    /// Layout types and complex types (lists, dicts, ranges, address, geo) are never indexable.
    /// </summary>
    public static bool IsIndexableType(FormFieldType type) => type switch
    {
        FormFieldType.Text => true,
        FormFieldType.Integer => true,
        FormFieldType.Decimal => true,
        FormFieldType.Currency => true, // amount column
        FormFieldType.Percentage => true,
        FormFieldType.Slider => true,
        FormFieldType.Rating => true,
        FormFieldType.Progress => true,
        FormFieldType.Boolean => true,
        FormFieldType.Checkbox => true,
        FormFieldType.Switch => true,
        FormFieldType.TriState => true,
        FormFieldType.Consent => true,
        FormFieldType.Date => true,
        FormFieldType.DateTime => true,
        FormFieldType.Time => true,
        FormFieldType.MonthYear => true,
        FormFieldType.Year => true,
        FormFieldType.Week => true,
        FormFieldType.Duration => true,
        FormFieldType.TimeZone => true,
        FormFieldType.JalaliDate => true,
        FormFieldType.JalaliDateTime => true,
        FormFieldType.Email => true,
        FormFieldType.Phone => true,
        FormFieldType.Url => true,
        FormFieldType.IpAddress => true,
        FormFieldType.NationalCode => true,
        FormFieldType.Iban => true,
        FormFieldType.PostalCode => true,
        FormFieldType.Country => true,
        FormFieldType.Culture => true,
        FormFieldType.Select => true,
        FormFieldType.Radio => true,
        FormFieldType.Autocomplete => true,
        FormFieldType.CascadingSelect => true,
        FormFieldType.Status => true,
        FormFieldType.Priority => true,
        FormFieldType.Likert => true,
        FormFieldType.Hidden => true, // scalar JSON only
        FormFieldType.UserLookup => true,
        FormFieldType.OrganizationUnitLookup => true,
        FormFieldType.RoleLookup => true,
        FormFieldType.EntityLookup => true,
        FormFieldType.FormRecordLookup => true,
        FormFieldType.Tag => true,
        FormFieldType.Tags => true,
        FormFieldType.Barcode => true,
        FormFieldType.QrCode => true,
        _ => false
    };
}
