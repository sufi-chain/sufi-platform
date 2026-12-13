using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

public sealed record CmsImageChange(string ElementId, Guid? FileId, string? Alt);

/// <summary>
/// Replace an image from CMS media (choose or upload), edit its alt text, or ask the assistant to propose a
/// generated image. Generation always goes through a confirmation card in the conversation.
/// </summary>
public partial class CmsImageDialog : CMSComponentBase
{
    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public CmsEditorMessage? Target { get; set; }
    [Parameter] public bool Saving { get; set; }
    [Parameter] public bool CanGenerate { get; set; }
    [Parameter] public EventCallback<CmsImageChange> OnApply { get; set; }
    [Parameter] public EventCallback<string> OnAskGenerate { get; set; }

    private Guid? _fileId;
    private string? _alt;
    private string? _generateDescription;
    private bool _wasOpen;

    private bool IsDirty => _fileId != null || !string.Equals(_alt ?? string.Empty, Target?.Alt ?? string.Empty, StringComparison.Ordinal);

    protected override void OnParametersSet()
    {
        if (Open && !_wasOpen)
        {
            _fileId = null;
            _alt = Target?.Alt;
            _generateDescription = null;
        }

        _wasOpen = Open;
    }

    private async Task ApplyAsync()
    {
        if (Target?.ElementId == null)
        {
            return;
        }

        await OnApply.InvokeAsync(new CmsImageChange(Target.ElementId, _fileId, _alt?.Trim()));
    }

    private async Task AskGenerateAsync()
    {
        if (Target?.ElementId == null || string.IsNullOrWhiteSpace(_generateDescription))
        {
            return;
        }

        await OpenChanged.InvokeAsync(false);
        await OnAskGenerate.InvokeAsync(string.Format(L["CmsEditor:GenerateImagePrompt"], Target.ElementId, _generateDescription.Trim()));
    }
}
