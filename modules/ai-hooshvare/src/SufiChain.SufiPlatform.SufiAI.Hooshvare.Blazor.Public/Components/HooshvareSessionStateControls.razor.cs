using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareSessionStateControls : AIHooshvarePublicComponentBase
{
    [Parameter] public bool PersistChatSession { get; set; }

    [Parameter] public EventCallback<bool> PersistChatSessionChanged { get; set; }

    [Parameter] public Guid? SessionId { get; set; }

    [Parameter] public bool ShowPersistToggle { get; set; } = true;

    [Parameter] public string? SessionContextSummary { get; set; }

    [Parameter] public bool Compact { get; set; }

    protected string PersistToggleAriaLabel =>
        PersistChatSession
            ? L["Hooshvare:SavedSession"]
            : L["Hooshvare:PersistChatSession"];

    protected Task TogglePersistAsync(MouseEventArgs _)
    {
        return PersistChatSessionChanged.InvokeAsync(!PersistChatSession);
    }
}
