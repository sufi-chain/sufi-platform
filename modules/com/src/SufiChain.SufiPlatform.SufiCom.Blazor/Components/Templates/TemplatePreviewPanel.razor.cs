using System.Globalization;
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
    [Parameter] public string? Culture { get; set; }

    private string PreviewDirection => IsRightToLeft(Culture) ? "rtl" : "ltr";

    private readonly List<TemplatePreviewValueRow> _rows = new();
    private string _rowSignature = string.Empty;

    private string? PreviewDocument => PreviewResult == null
        ? null
        : PreviewResult.ContentFormat == TemplateContentFormat.Html
            ? ApplyPreviewDirection(PreviewResult.RenderedContent, PreviewDirection)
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

    private string BuildPlainTextPreviewDocument(string content)
    {
        var encoded = WebUtility.HtmlEncode(content);
        return "<!DOCTYPE html><html dir=\"" + PreviewDirection + "\"><head><meta charset=\"utf-8\"><style>"
            + "body{margin:8px;font-family:system-ui,sans-serif}"
            + "pre{margin:0;white-space:pre-wrap;word-break:break-word}"
            + "</style></head><body><pre>"
            + encoded
            + "</pre></body></html>";
    }

    internal static string ApplyPreviewDirection(string? content, string direction)
    {
        var html = content ?? string.Empty;
        if (html.Contains("<html", StringComparison.OrdinalIgnoreCase))
        {
            if (html.Contains(" dir=", StringComparison.OrdinalIgnoreCase))
            {
                return html;
            }

            var htmlIndex = html.IndexOf("<html", StringComparison.OrdinalIgnoreCase);
            return html.Insert(htmlIndex + 5, " dir=\"" + direction + "\"");
        }

        return "<!DOCTYPE html><html dir=\"" + direction + "\"><head><meta charset=\"utf-8\"></head><body>"
            + html
            + "</body></html>";
    }

    internal static bool IsRightToLeft(string? culture)
    {
        var value = string.IsNullOrWhiteSpace(culture)
            ? CultureInfo.CurrentUICulture.Name
            : culture;
        return value.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("ar", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("he", StringComparison.OrdinalIgnoreCase);
    }
}
