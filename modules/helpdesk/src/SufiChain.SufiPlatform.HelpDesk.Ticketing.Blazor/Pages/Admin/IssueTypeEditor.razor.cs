using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class IssueTypeEditor
{
    [Parameter] public Guid IssueTypeId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketIssueTypeAppService TypesService => LazyGetRequiredService(ref _typesService);
    private ITicketIssueTypeAppService? _typesService;

    private ITicketWorkflowAppService WorkflowsService => LazyGetRequiredService(ref _workflowsService);
    private ITicketWorkflowAppService? _workflowsService;

    private SaveTicketIssueTypeInput? _input;
    private string _description = string.Empty;
    private string _icon = string.Empty;
    private string _color = string.Empty;
    private string _level = TicketIssueTypeLevel.Subtask.ToString();
    private string _workflowId = string.Empty;
    private string _formKey = string.Empty;
    private List<TicketWorkflowDto> _workflows = [];
    private List<TicketIssueTypeFormOptionDto> _forms = [];

    protected override async Task OnParametersSetAsync()
    {
        PageLayout.Title = L["Menu:TicketingIssueTypes"];
        var type = await TypesService.GetAsync(IssueTypeId);
        (PageLayout as IPageTrail).SetTail(
            new BreadcrumbItem(L["Menu:TicketingIssueTypes"], "/panel/admin/helpdesk/ticketing/issue-types"),
            new BreadcrumbItem(IssueTypeLabels.Name(type, L)));
        _input = new SaveTicketIssueTypeInput
        {
            ProjectId = type.ProjectId,
            Key = type.Key,
            Name = type.Name,
            Description = type.Description,
            Icon = type.Icon,
            Color = type.Color,
            DefaultWorkflowId = type.DefaultWorkflowId,
            CustomFieldFormDefinitionId = type.CustomFieldFormDefinitionId,
            CustomFieldFormKey = type.CustomFieldFormKey,
            Level = type.Level,
            SortOrder = type.SortOrder,
            IsActive = type.IsActive
        };
        _description = type.Description ?? string.Empty;
        _icon = type.Icon ?? string.Empty;
        _color = type.Color ?? string.Empty;
        _level = type.Level.ToString();
        _workflowId = type.DefaultWorkflowId?.ToString("D") ?? string.Empty;
        _formKey = type.CustomFieldFormKey ?? string.Empty;
        _workflows = await WorkflowsService.GetListAsync() ?? [];
        _forms = await TypesService.GetPublishedFormsAsync() ?? [];
    }

    private Task OnLevelChanged(string? value)
    {
        _level = value ?? TicketIssueTypeLevel.Subtask.ToString();
        return Task.CompletedTask;
    }

    private Task OnWorkflowChanged(string? value)
    {
        _workflowId = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private Task OnFormChanged(string? value)
    {
        _formKey = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        if (_input == null)
        {
            return;
        }

        _input.Description = _description;
        _input.Icon = _icon;
        _input.Color = _color;
        _input.Level = Enum.Parse<TicketIssueTypeLevel>(_level);
        _input.DefaultWorkflowId = Guid.TryParse(_workflowId, out var workflowId) ? workflowId : null;
        var form = _forms.FirstOrDefault(item => item.Key == _formKey);
        _input.CustomFieldFormKey = string.IsNullOrWhiteSpace(_formKey) ? null : _formKey;
        _input.CustomFieldFormDefinitionId = form?.Id;
        await TypesService.UpdateAsync(IssueTypeId, _input);
        await Message.SuccessAsync(L["Ticketing:Saved"]);
    }

    private async Task DeleteAsync()
    {
        await TypesService.DeleteAsync(IssueTypeId);
    }
}
