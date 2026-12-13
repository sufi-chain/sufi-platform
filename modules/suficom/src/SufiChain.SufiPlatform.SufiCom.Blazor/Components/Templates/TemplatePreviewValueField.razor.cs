using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Components.Templates;

public partial class TemplatePreviewValueField : SufiComComponentBase
{
    [Parameter, EditorRequired]
    public TemplatePreviewValueRow Row { get; set; } = default!;

    [Parameter]
    public EventCallback<TemplatePreviewValueRow> RowChanged { get; set; }

    private async Task OnChanged(string? value)
    {
        Row.Value = value ?? string.Empty;
        await RowChanged.InvokeAsync(Row);
    }
}

public sealed class TemplatePreviewValueRow
{
    public TemplatePreviewValueRow(string key, string value)
    {
        Key = key;
        Value = value;
    }

    public string Key { get; }

    public string Value { get; set; }
}
