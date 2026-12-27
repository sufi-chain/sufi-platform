using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin;

public partial class Notifications : TicketingComponentBase
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private NotificationPreferenceMatrix? _matrix;

    protected override void OnInitialized()
    {
        if (!HelpDeskEmbedded)
        {
            PageLayout.Title = L["Menu:TicketingNotifications"];
        }
    }

    private async Task RefreshAsync()
    {
        if (_matrix != null)
        {
            await _matrix.LoadAsync();
        }
    }
}
