using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.AgentCapacity;

public partial class AgentCapacityPage : TicketingComponentBase
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private IAgentCapacityAppService CapacityAppService => LazyGetRequiredService(ref _capacityAppService);
    private IAgentCapacityAppService? _capacityAppService;

    private List<CapacityRow> _rows = [];
    private bool _denied;

    protected override async Task OnInitializedAsync()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingAgentCapacity"];
        }
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var rows = await CapacityAppService.GetListAsync();
            _denied = false;
        _rows = rows.Select(row => new CapacityRow
        {
            UserId = row.UserId,
            DisplayName = string.IsNullOrWhiteSpace(row.DisplayName) ? row.UserId.ToString("N")[..8] : row.DisplayName,
            OpenTickets = row.OpenTickets,
            MaxOpenTickets = row.MaxOpenTickets,
            CapacityText = row.MaxOpenTickets.ToString()
        }).ToList();
        }
        catch (AbpAuthorizationException)
        {
            _denied = true;
            _rows = [];
        }
    }

    private async Task SaveAsync(CapacityRow row)
    {
        if (!int.TryParse(row.CapacityText, out var capacity))
        {
            return;
        }

        var saved = await CapacityAppService.SetAsync(new SetAgentCapacityInput
        {
            UserId = row.UserId,
            MaxOpenTickets = capacity
        });
        row.OpenTickets = saved.OpenTickets;
        row.MaxOpenTickets = saved.MaxOpenTickets;
        row.CapacityText = saved.MaxOpenTickets.ToString();
    }

    private sealed class CapacityRow
    {
        public Guid UserId { get; set; }

        public string DisplayName { get; set; } = string.Empty;

        public int OpenTickets { get; set; }

        public int MaxOpenTickets { get; set; }

        public string CapacityText { get; set; } = string.Empty;
    }
}
