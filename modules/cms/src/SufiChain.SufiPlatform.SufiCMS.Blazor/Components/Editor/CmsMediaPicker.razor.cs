using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.Gallery;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;
using SufiChain.SufiPlatform.SufiCMS.Media;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>Picks one CMS media image: choose from the <c>cms-media</c> structure or upload into its Uploads folder.</summary>
public partial class CmsMediaPicker : CMSComponentBase
{
    [Inject] protected ICmsMediaAppService MediaAppService { get; set; } = default!;
    [Inject] protected CmsPublicMediaLinks PublicMediaLinks { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;

    [Parameter] public Guid? Value { get; set; }
    [Parameter] public EventCallback<Guid?> ValueChanged { get; set; }
    [Parameter] public string? Label { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public bool AllowClear { get; set; } = true;

    private FileSelector? _selector;
    private bool _uploadOpen;
    private Guid? _resolvedId;
    private string? _fileName;
    private string? _suggestedAlt;
    private string? _absoluteUrl;

    /// <summary>Public path <c>/cms/media/{id}/{name}</c> for the selected file.</summary>
    public string? RelativeUrl => Value is { } id ? CmsUrls.Media(id, _fileName) : null;

    /// <summary>Absolute URL on the tenant public host. Editors copy this.</summary>
    public string? AbsolutePublicUrl => _absoluteUrl;

    public string? SuggestedAlt => string.IsNullOrWhiteSpace(_suggestedAlt) ? null : _suggestedAlt;

    public string? FileName => string.IsNullOrWhiteSpace(_fileName) ? null : _fileName;

    private string? PreviewUrl => Value is { } id ? CmsUrls.Media(id, _fileName) : null;

    protected override async Task OnParametersSetAsync()
    {
        if (Value is not Guid id)
        {
            _resolvedId = null;
            _fileName = null;
            _suggestedAlt = null;
            _absoluteUrl = null;
            return;
        }

        if (_resolvedId != id)
        {
            _resolvedId = id;
            try
            {
                var item = await MediaAppService.GetAsync(id);
                if (Value != id)
                {
                    return;
                }

                _fileName = item.Name;
                _suggestedAlt = item.Alt;
            }
            catch (Exception exception)
            {
                Logger.LogDebug(exception, "CMS media URL is shown without a file name. FileId={FileId}", id);
            }
        }

        _absoluteUrl = await PublicMediaLinks.GetAbsoluteAsync(id, _fileName);
    }

    private async Task OpenSelectorAsync()
    {
        if (_selector != null && !Disabled)
        {
            await _selector.ShowAsync();
        }
    }

    private Task OnFilesSelectedAsync(List<FileItemDto> files)
    {
        if (files.Count == 0)
        {
            return Task.CompletedTask;
        }

        Remember(files[0]);
        return SetAsync(files[0].Id);
    }

    private async Task OnUploadCompletedAsync(List<FileItemDto> files)
    {
        _uploadOpen = false;
        if (files.FirstOrDefault() is { } file)
        {
            Remember(file);
            await SetAsync(file.Id);
        }
    }

    private async Task CopyUrlAsync()
    {
        if (string.IsNullOrWhiteSpace(AbsolutePublicUrl))
        {
            return;
        }

        try
        {
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", AbsolutePublicUrl);
            await Message.SuccessAsync(L["CmsEditor:UrlCopied"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    private void Remember(FileItemDto file)
    {
        _resolvedId = file.Id;
        _fileName = string.IsNullOrWhiteSpace(file.OriginalName) ? file.Name : file.OriginalName;
        _suggestedAlt = file.Alt;
    }

    private async Task OnUploadErrorAsync(string error) => await Message.ErrorAsync(error);

    private Task ClearAsync()
    {
        _resolvedId = null;
        _fileName = null;
        _suggestedAlt = null;
        return SetAsync(null);
    }

    private async Task SetAsync(Guid? id)
    {
        Value = id;
        await ValueChanged.InvokeAsync(id);
    }

    private static FileType ImageFileType => FileType.Image;
}
