using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;

/// <summary>
/// New-ticket project choice. A project is required when the tenant has one.
/// The current list or board context wins over the single-project default.
/// </summary>
public sealed class TicketIntakeProjectPicker
{
    public bool Loading { get; private set; } = true;

    public bool AllowNoProject { get; private set; }

    public bool ProjectRequired { get; private set; }

    public IReadOnlyList<TicketIntakeProjectOptionDto> Projects { get; private set; } = [];

    public string ProjectId { get; private set; } = string.Empty;

    public Guid SelectedProjectId { get; private set; }

    public string? InitialStatusName =>
        Projects.FirstOrDefault(project => project.Id == SelectedProjectId)?.InitialStatusName;

    public void Apply(TicketIntakeProjectsDto choices, Guid? preferredProjectId = null)
    {
        Loading = false;
        AllowNoProject = choices.AllowNoProject;
        Projects = choices.Projects ?? [];
        ProjectRequired = false;
        if (preferredProjectId is Guid preferred &&
            preferred != Guid.Empty &&
            Projects.Any(project => project.Id == preferred))
        {
            Set(preferred.ToString("D"));
            return;
        }

        if (!AllowNoProject && Projects.Count == 1)
        {
            Set(Projects[0].Id.ToString("D"));
            return;
        }

        Set(string.Empty);
    }

    public void Change(string? value)
    {
        ProjectRequired = false;
        Set(value);
    }

    public bool AcceptsSelection()
    {
        if (AllowNoProject || SelectedProjectId != Guid.Empty)
        {
            ProjectRequired = false;
            return true;
        }

        ProjectRequired = true;
        return false;
    }

    private void Set(string? value)
    {
        ProjectId = value ?? string.Empty;
        SelectedProjectId = Guid.TryParse(ProjectId, out var projectId) ? projectId : Guid.Empty;
    }
}
