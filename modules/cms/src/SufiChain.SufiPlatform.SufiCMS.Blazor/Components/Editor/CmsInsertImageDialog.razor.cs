using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>An image chosen for the post body. <see cref="Url"/> is the public <c>/cms/media</c> path.</summary>
public sealed record CmsInsertedImage(string Url, string? Alt);

/// <summary>Picks or uploads a CMS image and inserts it at the post cursor.</summary>
public partial class CmsInsertImageDialog : CMSComponentBase
{
    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public EventCallback<CmsInsertedImage> OnInsert { get; set; }

    private CmsMediaPicker? _picker;
    private Guid? _fileId;
    private string? _alt;
    private bool _altEdited;
    private bool _wasOpen;

    protected override void OnParametersSet()
    {
        if (Open && !_wasOpen)
        {
            _fileId = null;
            _alt = null;
            _altEdited = false;
        }

        _wasOpen = Open;
    }

    private void MarkAltEdited() => _altEdited = true;

    private Task OnFileChanged(Guid? id)
    {
        _fileId = id;
        if (!_altEdited)
        {
            _alt = _picker?.SuggestedAlt;
        }

        return Task.CompletedTask;
    }

    private Task CloseAsync() => OpenChanged.InvokeAsync(false);

    /// <summary>Typed alt wins. Otherwise the file alt, then the file name, so the inserted image has alt text.</summary>
    public static string? ChooseAlt(string? typed, string? suggested, string? fileName)
    {
        var alt = string.IsNullOrWhiteSpace(typed) ? suggested : typed.Trim();
        if (string.IsNullOrWhiteSpace(alt))
        {
            alt = fileName;
        }

        return string.IsNullOrWhiteSpace(alt) ? null : alt;
    }

    private async Task InsertAsync()
    {
        var url = _picker?.RelativeUrl;
        if (_fileId == null || string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        var alt = ChooseAlt(_alt, _picker?.SuggestedAlt, _picker?.FileName);
        await OnInsert.InvokeAsync(new CmsInsertedImage(url, alt));
        await OpenChanged.InvokeAsync(false);
    }
}
