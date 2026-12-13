using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class WorkflowEditor
{
    [Parameter] public Guid WorkflowId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private ITicketWorkflowAppService WorkflowsService => LazyGetRequiredService(ref _service);
    private ITicketWorkflowAppService? _service;

    private TicketWorkflowDto? _workflow;
    private string _newStatusName = string.Empty;
    private string _newStatusColor = "#2563eb";
    private bool _newPauses;
    private bool _newStops;
    private bool _newFinal;
    private bool _newCancelled;
    private string _portalEn = string.Empty;
    private string _transitionName = string.Empty;
    private string _fromStatus = string.Empty;
    private string _toStatus = string.Empty;
    private string _newCategory = nameof(TicketWorkflowStatusCategory.ToDo);
    private string _copyProject = string.Empty;
    private List<HelpDeskProjectListDto> _projects = [];
    private IHelpDeskProjectAppService? _projectService;
    private bool _requireComment;
    private string _formId = string.Empty;
    private List<TicketTransitionFormOptionDto> _forms = [];

    protected override async Task OnParametersSetAsync()
    {
        PageLayout.Title = L["Menu:TicketingWorkflows"];
        _workflow = await WorkflowsService.GetAsync(WorkflowId);
        _forms = await WorkflowsService.GetPublishedFormsAsync() ?? [];
        (PageLayout as IPageTrail).SetTail(
            new BreadcrumbItem(L["Menu:TicketingWorkflows"], "/panel/admin/helpdesk/ticketing/workflows"),
            new BreadcrumbItem(_workflow.Name));
        await LoadProjectsAsync();
    }

    private async Task LoadProjectsAsync()
    {
        if (_workflow?.ProjectId != null)
        {
            _projects = [];
            return;
        }

        try
        {
            var page = await LazyGetRequiredService(ref _projectService)
                .GetListAsync(new GetHelpDeskProjectsInput { MaxResultCount = 100, IsActive = true });
            _projects = page.Items.ToList();
            _copyProject = _projects.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        }
        catch (AbpAuthorizationException)
        {
            _projects = [];
        }
    }

    private string CategoryLabel(TicketWorkflowStatusCategory category) => category switch
    {
        TicketWorkflowStatusCategory.InProgress => L["Ticketing:StatusCategoryInProgress"],
        TicketWorkflowStatusCategory.Done => L["Ticketing:StatusCategoryDone"],
        _ => L["Ticketing:StatusCategoryToDo"]
    };

    private async Task SaveAsync()
    {
        if (_workflow == null)
        {
            return;
        }

        _workflow = await WorkflowsService.UpdateAsync(WorkflowId, new SaveTicketWorkflowInput
        {
            Name = _workflow.Name,
            ProjectId = _workflow.ProjectId,
            IsDefault = _workflow.IsDefault
        });
        await Message.SuccessAsync(L["Ticketing:WorkflowSaved"]);
    }

    private async Task AddStatusAsync()
    {
        if (string.IsNullOrWhiteSpace(_newStatusName))
        {
            return;
        }

        _workflow = await WorkflowsService.AddStatusAsync(WorkflowId, new SaveTicketWorkflowStatusInput
        {
            Name = _newStatusName,
            NameEn = _newStatusName,
            Color = _newStatusColor,
            PausesSla = _newPauses,
            StopsSla = _newStops,
            IsFinal = _newFinal,
            IsCancelled = _newCancelled,
            Category = Enum.TryParse<TicketWorkflowStatusCategory>(_newCategory, out var category)
                ? category
                : TicketWorkflowStatusCategory.ToDo,
            ShowOnPortal = true,
            PortalEn = _portalEn,
            SortOrder = _workflow?.Statuses.Count ?? 0
        });
        _newStatusName = string.Empty;
    }

    private async Task DeleteStatusAsync(Guid statusId)
    {
        try
        {
            _workflow = await WorkflowsService.DeleteStatusAsync(WorkflowId, statusId);
        }
        catch (Volo.Abp.BusinessException)
        {
            await Message.WarnAsync(L["Ticketing:StatusInUse", 0]);
        }
    }

    private async Task AddTransitionAsync()
    {
        if (!Guid.TryParse(_toStatus, out var to) || string.IsNullOrWhiteSpace(_transitionName))
        {
            return;
        }

        Guid? from = Guid.TryParse(_fromStatus, out var parsed) ? parsed : null;
        _workflow = await WorkflowsService.AddTransitionAsync(WorkflowId, new SaveTicketWorkflowTransitionInput
        {
            FromStatusId = from,
            ToStatusId = to,
            Name = _transitionName,
            RequireComment = _requireComment,
            FormDefinitionId = Guid.TryParse(_formId, out var formId) ? formId : null
        });
        _transitionName = string.Empty;
    }

    private async Task CopyToProjectAsync()
    {
        if (!Guid.TryParse(_copyProject, out var projectId))
        {
            return;
        }

        await WorkflowsService.CopyToProjectAsync(WorkflowId, new CopyTicketWorkflowToProjectInput
        {
            ProjectId = projectId
        });
        await Message.SuccessAsync(L["Ticketing:WorkflowSaved"]);
    }

    private async Task UpdateScreenAsync(Guid transitionId)
    {
        _workflow = await WorkflowsService.UpdateTransitionScreenAsync(WorkflowId, transitionId, new SaveTicketWorkflowTransitionInput
        {
            RequireComment = _requireComment,
            FormDefinitionId = Guid.TryParse(_formId, out var formId) ? formId : null
        });
    }

    private async Task DeleteTransitionAsync(Guid transitionId)
    {
        _workflow = await WorkflowsService.DeleteTransitionAsync(WorkflowId, transitionId);
    }

    private string StatusName(Guid? id)
    {
        if (id == null)
        {
            return L["Ticketing:AnyStatus"];
        }

        return _workflow?.Statuses.FirstOrDefault(status => status.Id == id)?.Name ?? id.Value.ToString("N")[..8];
    }
}
