using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Components.Templates;

public partial class TemplateMailboxPreview : SufiComComponentBase
{
    [Parameter] public RenderTemplateOutput? PreviewResult { get; set; }
    [Parameter] public string TemplateKey { get; set; } = string.Empty;
    [Parameter] public string SenderName { get; set; } = "noreply@example.com";
    [Parameter] public string? Culture { get; set; }

    private string PreviewDirection => TemplatePreviewPanel.IsRightToLeft(Culture) ? "rtl" : "ltr";

    private string HtmlPreviewDocument => TemplatePreviewPanel.ApplyPreviewDirection(
        PreviewResult?.RenderedContent,
        PreviewDirection);

    private string SenderInitial => string.IsNullOrWhiteSpace(SenderName)
        ? "M"
        : SenderName[..1].ToUpperInvariant();
}
