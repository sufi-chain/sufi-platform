using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Public.Components.Shared;

public partial class DeliveryStateBadge : SufiComPublicComponentBase
{
    [Parameter]
    public DeliveryState State { get; set; }

    protected virtual SbColor GetStateColor(DeliveryState state)
    {
        return state switch
        {
            DeliveryState.Queued => SbColor.Secondary,
            DeliveryState.Sending => SbColor.Info,
            DeliveryState.Sent => SbColor.Primary,
            DeliveryState.Delivered => SbColor.Success,
            DeliveryState.Failed => SbColor.Danger,
            DeliveryState.Expired => SbColor.Warning,
            _ => SbColor.Secondary
        };
    }

    protected virtual string GetStateText()
    {
        return L[$"DeliveryState.{State}"];
    }
}
