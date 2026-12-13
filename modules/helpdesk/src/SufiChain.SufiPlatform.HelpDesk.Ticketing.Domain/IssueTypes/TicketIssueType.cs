using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public class TicketIssueType : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string Key { get; protected set; } = string.Empty;

    public string Name { get; protected set; } = string.Empty;

    public string? Description { get; protected set; }

    public string? Icon { get; protected set; }

    public string? Color { get; protected set; }

    public Guid? DefaultWorkflowId { get; protected set; }

    public Guid? CustomFieldFormDefinitionId { get; protected set; }

    public string? CustomFieldFormKey { get; protected set; }

    public TicketIssueTypeLevel Level { get; protected set; }

    public int SortOrder { get; protected set; }

    public bool IsActive { get; protected set; }

    protected TicketIssueType()
    {
    }

    public TicketIssueType(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        string key,
        string name,
        TicketIssueTypeLevel level,
        int sortOrder,
        string? icon = null,
        string? color = null)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        Key = NormalizeKey(key);
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxIssueTypeNameLength);
        Level = level;
        SortOrder = sortOrder;
        Icon = Trim(icon, TicketingConsts.MaxIssueTypeIconLength);
        Color = Trim(color, TicketingConsts.MaxWorkflowColorLength);
        IsActive = true;
    }

    public virtual void SetKey(string key) => Key = NormalizeKey(key);

    public virtual void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxIssueTypeNameLength);

    public virtual void SetDescription(string? description) =>
        Description = Trim(description, TicketingConsts.MaxIssueTypeDescriptionLength);

    public virtual void SetIcon(string? icon) =>
        Icon = Trim(icon, TicketingConsts.MaxIssueTypeIconLength);

    public virtual void SetColor(string? color) =>
        Color = Trim(color, TicketingConsts.MaxWorkflowColorLength);

    public virtual void SetDefaultWorkflow(Guid? workflowId) => DefaultWorkflowId = workflowId;

    public virtual void SetCustomFieldForm(Guid? formDefinitionId, string? formKey)
    {
        CustomFieldFormDefinitionId = formDefinitionId;
        CustomFieldFormKey = Trim(formKey, TicketingConsts.MaxCustomFieldKeyLength);
    }

    public virtual void SetLevel(TicketIssueTypeLevel level) => Level = level;

    public virtual void SetSortOrder(int sortOrder) => SortOrder = sortOrder;

    public virtual void SetActive(bool isActive) => IsActive = isActive;

    public static string NormalizeKey(string key)
    {
        var normalized = Check.NotNullOrWhiteSpace(key, nameof(key), TicketingConsts.MaxIssueTypeKeyLength)
            .Trim()
            .ToLowerInvariant();
        if (normalized.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not '-' and not '_'))
        {
            throw new BusinessException(TicketingErrorCodes.IssueTypeKeyInvalid)
                .WithData("Key", key);
        }

        return normalized;
    }

    private static string? Trim(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }
}
