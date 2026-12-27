using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin.Budgets;

public partial class BudgetProject
{
    [Parameter] public Guid ProjectId { get; set; }

    [SupplyParameterFromQuery(Name = "epic")]
    public string? Epic { get; set; }

    private ITicketSprintAppService Sprints => LazyGetRequiredService(ref _sprints);
    private ITicketSprintAppService? _sprints;

    private string _epicKey = string.Empty;
    private Guid? _epicId;
    private List<TicketEpicProgressDto> _epics = [];

    protected override async Task OnParametersSetAsync()
    {
        _epicKey = Epic ?? string.Empty;
        _epicId = Guid.TryParse(_epicKey, out var epicId) ? epicId : null;
        try
        {
            _epics = await Sprints.GetEpicProgressAsync(ProjectId);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Epic progress could not be loaded for budget {ProjectId}.", ProjectId);
            _epics = [];
        }
    }

    private void OnEpicChanged(string? value)
    {
        _epicKey = value ?? string.Empty;
        _epicId = Guid.TryParse(_epicKey, out var id) ? id : null;
    }
}
