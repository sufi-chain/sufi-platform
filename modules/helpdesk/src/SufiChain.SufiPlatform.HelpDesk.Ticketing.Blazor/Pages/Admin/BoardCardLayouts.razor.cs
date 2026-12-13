using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using Volo.Abp.Authorization;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class BoardCardLayouts
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketBoardCardLayoutAppService Layouts => LazyGetRequiredService(ref _layouts);
    private ITicketBoardCardLayoutAppService? _layouts;
    private IHelpDeskProjectAppService Projects => LazyGetRequiredService(ref _projects);
    private IHelpDeskProjectAppService? _projects;
    private ITicketBoardAppService Boards => LazyGetRequiredService(ref _boardsService);
    private ITicketBoardAppService? _boardsService;
    private Guid? _editorId;

    private bool _canListProjects;
    private List<HelpDeskProjectListDto> _projectsList = [];
    private List<TicketBoardDto> _boards = [];
    private List<TicketBoardCardLayoutDto> _items = [];
    private string _projectId = string.Empty;
    private string _name = string.Empty;
    private string _boardId = string.Empty;

    private string ProjectId
    {
        get => _projectId;
        set
        {
            if (_projectId == value)
            {
                return;
            }

            _projectId = value;
            _ = ReloadAsync();
        }
    }

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(PageLayout, L["Menu:TicketingBoardCardLayout"]);
        _canListProjects = await IsGrantedAsync(HelpDeskPermissions.Projects.Default);
        if (_canListProjects)
        {
            try
            {
                var page = await Projects.GetListAsync(new GetHelpDeskProjectsInput { MaxResultCount = 100, IsActive = true });
                _projectsList = page.Items.ToList();
            }
            catch (AbpAuthorizationException)
            {
                _canListProjects = false;
                _projectsList = [];
            }
        }

        _projectId = HelpDeskProjectId?.ToString() ?? _projectsList.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        _name = L["Ticketing:CardLayoutDefaultName"];
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId))
        {
            _items = [];
            _boards = [];
            _boardId = string.Empty;
            return;
        }

        _items = await Layouts.GetListAsync(projectId);
        _boards = await Boards.GetListAsync(projectId);
        if (!Guid.TryParse(_boardId, out var selected) || _boards.All(board => board.Id != selected))
        {
            _boardId = (_boards.FirstOrDefault(board => board.IsDefault) ?? _boards.FirstOrDefault())?.Id.ToString() ?? string.Empty;
        }
    }

    private async Task ReloadAsync()
    {
        await LoadAsync();
        await InvokeAsync(StateHasChanged);
    }

    private Task OpenAsync(Guid id)
    {
        _editorId = id;
        return Task.CompletedTask;
    }

    private async Task CreateAsync()
    {
        if (!Guid.TryParse(_projectId, out var projectId))
        {
            return;
        }

        if (!Guid.TryParse(_boardId, out var boardId) || boardId == Guid.Empty)
        {
            return;
        }

        var created = await Layouts.CreateAsync(new CreateTicketBoardCardLayoutInput
        {
            ProjectId = projectId,
            BoardId = boardId,
            DisplayName = _name
        });
        _editorId = created.Id;
        await LoadAsync();
    }
}
