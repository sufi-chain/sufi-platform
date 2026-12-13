using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class IssueTypes
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketIssueTypeAppService TypesService => LazyGetRequiredService(ref _typesService);
    private ITicketIssueTypeAppService? _typesService;

    private IHelpDeskProjectAppService ProjectsService => LazyGetRequiredService(ref _projectsService);
    private IHelpDeskProjectAppService? _projectsService;

    private List<HelpDeskProjectListDto> _projects = [];
    private List<TicketIssueTypeDto> _items = [];
    private string _projectValue = string.Empty;
    private Guid _projectId;
    private Guid? _editorId;

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingIssueTypes"];
        }
        var page = await ProjectsService.GetListAsync(new GetHelpDeskProjectsInput
        {
            IsActive = true,
            MaxResultCount = 100
        });
        _projects = page.Items.ToList();
        if (HelpDeskProjectId is Guid projectId)
        {
            await OnProjectChanged(projectId.ToString("D"));
        }
    }

    private async Task OnProjectChanged(string? value)
    {
        _projectValue = value ?? string.Empty;
        _projectId = Guid.TryParse(_projectValue, out var id) ? id : Guid.Empty;
        _items = _projectId == Guid.Empty
            ? []
            : await TypesService.GetListByProjectAsync(_projectId) ?? [];
    }

    private Task OpenAsync(Guid id)
    {
        _editorId = id;
        return Task.CompletedTask;
    }

    private async Task CreateAsync()
    {
        if (_projectId == Guid.Empty)
        {
            return;
        }

        var created = await TypesService.CreateAsync(new SaveTicketIssueTypeInput
        {
            ProjectId = _projectId,
            Key = "type-" + Guid.NewGuid().ToString("N")[..8],
            Name = L["Ticketing:IssueTypeAdd"],
            Level = TicketIssueTypeLevel.Subtask,
            IsActive = true
        });
        _items = await TypesService.GetListByProjectAsync(_projectId) ?? [];
        _editorId = created.Id;
    }
}
