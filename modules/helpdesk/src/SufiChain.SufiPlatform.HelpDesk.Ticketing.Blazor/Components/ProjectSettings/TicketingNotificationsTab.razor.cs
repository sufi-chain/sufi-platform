using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingNotificationsTab
{
    [Parameter] public Guid ProjectId { get; set; }
}
