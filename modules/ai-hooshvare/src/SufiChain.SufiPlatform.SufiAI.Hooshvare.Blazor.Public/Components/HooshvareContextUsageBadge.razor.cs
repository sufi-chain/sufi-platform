using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareContextUsageBadge : AIHooshvarePublicComponentBase
{
    [Parameter] public HooshvareContextUsageDto? Usage { get; set; }
    [Parameter] public bool HideWhenNormal { get; set; }

    protected SbColor BadgeColor => Usage?.WarningState switch
    {
        "HardStop" => SbColor.Danger,
        "Summarize" => SbColor.Warning,
        "Warning" => SbColor.Warning,
        _ => SbColor.Info
    };
}
