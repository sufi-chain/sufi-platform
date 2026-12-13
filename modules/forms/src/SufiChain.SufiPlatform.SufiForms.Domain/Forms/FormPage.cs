using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// A page of a form definition. A page can hold the same show/skip/next rules as a field.
/// </summary>
public class FormPage : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid FormDefinitionId { get; protected set; }

    public virtual string Key { get; protected set; } = null!;

    public virtual string DisplayName { get; protected set; } = null!;

    public virtual int DisplayOrder { get; protected set; }

    public virtual ICollection<FormPageBranchRule> BranchRules { get; protected set; } = new List<FormPageBranchRule>();

    protected FormPage()
    {
    }

    public FormPage(Guid id, string key, string displayName, int displayOrder = 0)
        : base(id)
    {
        SetKey(key);
        SetDisplayName(displayName);
        DisplayOrder = displayOrder;
    }

    public virtual FormPage SetKey(string key)
    {
        Key = Check.NotNullOrWhiteSpace(key, nameof(key), SufiFormsConsts.MaxKeyLength).Trim();
        return this;
    }

    public virtual FormPage SetDisplayName(string displayName)
    {
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), SufiFormsConsts.MaxDisplayNameLength);
        return this;
    }

    public virtual FormPage SetDisplayOrder(int displayOrder)
    {
        DisplayOrder = displayOrder;
        return this;
    }

    public virtual void ReplaceBranchRules(IEnumerable<FormPageBranchRule> rules, Guid? tenantId)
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

    internal virtual void Attach(Guid formDefinitionId, Guid? tenantId)
    {
        FormDefinitionId = formDefinitionId;
        TenantId = tenantId;
        foreach (var rule in BranchRules)
        {
            rule.Attach(Id, tenantId);
        }
    }
}
