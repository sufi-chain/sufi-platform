using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Workflows
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketWorkflowAppService WorkflowsService => LazyGetRequiredService(ref _service);
    private ITicketWorkflowAppService? _service;
    private List<TicketWorkflowDto> _items = [];
    private Guid? _editorId;

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingWorkflows"];
        }
        _items = await WorkflowsService.GetListAsync();
    }

    private Task OpenAsync(Guid id)
    {
        _editorId = id;
        return Task.CompletedTask;
    }

    private async Task CreateAsync()
    {
        var created = await WorkflowsService.CreateAsync(new SaveTicketWorkflowInput
        {
            Name = L["Ticketing:WorkflowNewName"],
            IsDefault = _items.Count == 0
        });
        _editorId = created.Id;
        _items = await WorkflowsService.GetListAsync();
    }
}
