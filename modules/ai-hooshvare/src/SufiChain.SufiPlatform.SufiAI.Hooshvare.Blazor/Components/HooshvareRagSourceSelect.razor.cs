using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

public partial class HooshvareRagSourceSelect : AIHooshvareComponentBase
{
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    protected string SelectedValue => HooshvareRagSourceNames.Normalize(Value) ?? string.Empty;

    protected string DefaultLabel => L["Hooshvare:RagSourceDefault"].Value;

    protected string GetSourceLabel(string sourceName) =>
        L[HooshvareRagSourceNames.GetDisplayNameKey(sourceName)].Value;

    protected virtual Task OnValueChangedAsync(string? value) =>
        ValueChanged.InvokeAsync(HooshvareRagSourceNames.Normalize(value));
}
