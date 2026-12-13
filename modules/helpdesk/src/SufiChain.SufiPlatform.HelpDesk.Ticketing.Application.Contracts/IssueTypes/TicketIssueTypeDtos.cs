using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public class TicketIssueTypeDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public string? Color { get; set; }

    public Guid? DefaultWorkflowId { get; set; }

    public Guid? CustomFieldFormDefinitionId { get; set; }

    public string? CustomFieldFormKey { get; set; }

    public TicketIssueTypeLevel Level { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }
}

public class SaveTicketIssueTypeInput
{
    [Required]
    public Guid ProjectId { get; set; }

    [Required]
    [StringLength(TicketingConsts.MaxIssueTypeKeyLength)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [StringLength(TicketingConsts.MaxIssueTypeNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(TicketingConsts.MaxIssueTypeDescriptionLength)]
    public string? Description { get; set; }

    [StringLength(TicketingConsts.MaxIssueTypeIconLength)]
    public string? Icon { get; set; }

    [StringLength(TicketingConsts.MaxWorkflowColorLength)]
    public string? Color { get; set; }

    public Guid? DefaultWorkflowId { get; set; }

    public Guid? CustomFieldFormDefinitionId { get; set; }

    [StringLength(TicketingConsts.MaxCustomFieldKeyLength)]
    public string? CustomFieldFormKey { get; set; }

    public TicketIssueTypeLevel Level { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

public class TicketIssueTypeFormOptionDto
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}

public class TicketCustomFieldInput
{
    [Required]
    [StringLength(TicketingConsts.MaxCustomFieldKeyLength)]
    public string FieldKey { get; set; } = string.Empty;

    [StringLength(TicketingConsts.MaxCustomFieldTextLength)]
    public string? Value { get; set; }
}

public class TicketCustomFieldValueDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string? Value { get; set; }

    public TicketCustomFieldValueKind Kind { get; set; }
}
