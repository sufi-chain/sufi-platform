using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Components.Templates;

public partial class TemplatePreviewDialog : SufiComComponentBase
{
    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public RenderTemplateOutput? PreviewResult { get; set; }
    [Parameter] public Dictionary<string, string> TestData { get; set; } = new();
    [Parameter] public EventCallback<Dictionary<string, string>> TestDataChanged { get; set; }
    [Parameter] public bool Loading { get; set; }
    [Parameter] public EventCallback OnRefresh { get; set; }
    [Parameter] public string? Culture { get; set; }

    private Task CloseAsync() => OpenChanged.InvokeAsync(false);
}
