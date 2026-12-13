using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

public class TicketIntakeOptionDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class TicketIntakeProgressDto
{
    public bool IsActive { get; set; }

    public Guid? DraftId { get; set; }

    public bool IsComplete { get; set; }

    public string? StepKey { get; set; }

    public string? Prompt { get; set; }

    public string? FieldKey { get; set; }

    public bool AllowCustomAnswer { get; set; }

    public Guid? FormDefinitionId { get; set; }

    public List<TicketIntakeOptionDto> Options { get; set; } = new();
}

public class TicketIntakeProjectOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Initial status of the project's default workflow, when one exists.</summary>
    public string? InitialStatusName { get; set; }
}

public class TicketIntakeProjectsDto
{
    public bool AllowNoProject { get; set; }

    public List<TicketIntakeProjectOptionDto> Projects { get; set; } = new();
}

public class StartTicketIntakeInput
{
    public Guid ProjectId { get; set; }

    public string? AnonymousVisitorId { get; set; }
}

public class AnswerTicketIntakeInput
{
    public Guid DraftId { get; set; }

    public string? AnonymousVisitorId { get; set; }

    public string StepKey { get; set; } = string.Empty;

    public string? FieldKey { get; set; }

    public string? SelectedValue { get; set; }

    public string? Text { get; set; }

    public bool IsCustomAnswer { get; set; }
}

public class TicketIntakeOrganizationUnitOptionDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;
}

public class TicketIntakeFormOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class TicketIntakeCategoryInput
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public Guid? OrganizationUnitId { get; set; }
}

public class TicketIntakeFormBindingInput
{
    public Guid Id { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public Guid? CategoryId { get; set; }

    public Guid FormDefinitionId { get; set; }

    public int SortOrder { get; set; }
}

public class TicketIntakeSettingsDto
{
    public bool OuStepEnabled { get; set; }

    public bool CategoryStepEnabled { get; set; }

    public bool FormStepEnabled { get; set; }

    public TicketIntakeOuMode OuMode { get; set; } = TicketIntakeOuMode.Selection;

    public Guid? OuRootId { get; set; }

    public List<Guid> SelectedOrganizationUnitIds { get; set; } = new();

    public List<TicketIntakeCategoryInput> Categories { get; set; } = new();

    public List<TicketIntakeFormBindingInput> FormBindings { get; set; } = new();

    public List<TicketIntakeOrganizationUnitOptionDto> OrganizationUnits { get; set; } = new();

    public List<TicketIntakeFormOptionDto> PublishedForms { get; set; } = new();
}

public class TicketIntakeStateDto
{
    public string? OrganizationUnitName { get; set; }

    public string? CategoryName { get; set; }

    public bool FormCompleted { get; set; }

    public List<TicketIntakeStoredAnswerDto> FormAnswers { get; set; } = new();

    public List<Tickets.TicketIntakeAnswerLineDto> Lines { get; set; } = new();
}

public class TicketIntakeStoredAnswerDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string? Text { get; set; }

    public string? SelectedOptionKey { get; set; }

    public bool IsCustomAnswer { get; set; }
}
