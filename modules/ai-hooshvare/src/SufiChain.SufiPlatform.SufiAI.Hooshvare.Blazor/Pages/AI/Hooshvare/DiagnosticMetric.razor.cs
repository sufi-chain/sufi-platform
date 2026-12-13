using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Pages.AI.Hooshvare;

public partial class DiagnosticMetric : AIHooshvareComponentBase
{
    [Parameter]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public string Value { get; set; } = string.Empty;
}
