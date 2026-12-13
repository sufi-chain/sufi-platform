using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Public.Components.Shared;

public partial class MessagePriorityBadge : SufiComPublicComponentBase
{
    [Parameter]
    public MessagePriority Priority { get; set; }

    protected virtual SbColor GetPriorityColor(MessagePriority priority)
    {
        return priority switch
        {
            MessagePriority.Low => SbColor.Secondary,
            MessagePriority.Normal => SbColor.Info,
            MessagePriority.High => SbColor.Warning,
            MessagePriority.Urgent => SbColor.Danger,
            _ => SbColor.Secondary
        };
    }

    protected virtual string GetPriorityText()
    {
        return L[$"Priority.{Priority}"];
    }
}
