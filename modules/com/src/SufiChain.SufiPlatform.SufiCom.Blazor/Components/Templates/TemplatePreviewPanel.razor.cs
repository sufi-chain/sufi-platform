using System.Net;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Components.Templates;

public partial class TemplatePreviewPanel : SufiComComponentBase
{
    [Parameter] public RenderTemplateOutput? PreviewResult { get; set; }
    [Parameter] public Dictionary<string, string> TestData { get; set; } = new();
    [Parameter] public EventCallback<Dictionary<string, string>> TestDataChanged { get; set; }
    [Parameter] public bool Loading { get; set; }
    [Parameter] public EventCallback OnRefresh { get; set; }
    [Parameter] public string PreviewFrameClass { get; set; } = "communication-template-preview-frame";

    private readonly List<TemplatePreviewValueRow> _rows = new();
    private string _rowSignature = string.Empty;

    private string? PreviewDocument => PreviewResult == null
        ? null
        : PreviewResult.ContentFormat == TemplateContentFormat.Html
            ? PreviewResult.RenderedContent
            : BuildPlainTextPreviewDocument(PreviewResult.RenderedContent);

    protected override void OnParametersSet()
    {
        var keys = TestData.Keys.OrderBy(key => key, StringComparer.OrdinalIgnoreCase).ToArray();
        var signature = string.Join("\u001f", keys);
        if (signature == _rowSignature)
        {
            return;
        }

        _rowSignature = signature;
        var previous = _rows.ToDictionary(row => row.Key, row => row.Value, StringComparer.OrdinalIgnoreCase);
        _rows.Clear();
        foreach (var key in keys)
        {
            var value = previous.TryGetValue(key, out var typed) ? typed : TestData[key];
            _rows.Add(new TemplatePreviewValueRow(key, value));
        }
    }

    private async Task OnRowChanged(TemplatePreviewValueRow row)
    {
        TestData[row.Key] = row.Value;
        await TestDataChanged.InvokeAsync(TestData);
    }

    private string GetPreviewFrameClass() =>
        string.IsNullOrWhiteSpace(PreviewFrameClass)
            ? "communication-template-preview-frame"
            : $"communication-template-preview-frame {PreviewFrameClass}";

    private static string BuildPlainTextPreviewDocument(string content)
    {
        var encoded = WebUtility.HtmlEncode(content);
        return "<!DOCTYPE html><html dir=\"ltr\"><head><meta charset=\"utf-8\"><style>"
            + "body{margin:8px;font-family:system-ui,sans-serif}"
            + "pre{margin:0;white-space:pre-wrap;word-break:break-word}"
            + "</style></head><body><pre>"
            + encoded
            + "</pre></body></html>";
    }
}
