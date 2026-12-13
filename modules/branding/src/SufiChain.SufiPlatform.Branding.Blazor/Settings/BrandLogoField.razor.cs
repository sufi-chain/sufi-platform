using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Editors;

namespace SufiChain.SufiPlatform.Branding.Blazor.Settings;

/// <summary>
/// A logo/image URL field that also lets the user pick (or upload) an image from the
/// File Manager public gallery via <see cref="IFileGalleryDialogService"/>.
/// </summary>
public partial class BrandLogoField : BrandingComponentBase
{
    [Parameter] public string? Label { get; set; }
    [Parameter] public string? HelperText { get; set; }
    [Parameter] public string? Value { get; set; }
    [Parameter] public EventCallback<string?> ValueChanged { get; set; }
    [Parameter] public BrandAssetPreviewSize PreviewSize { get; set; } = BrandAssetPreviewSize.Logo;

    /// <summary>
    /// Shared gallery dialog service cascaded from the settings group parent.
    /// </summary>
    [CascadingParameter(Name = FileGalleryDialogService.CascadeName)]
    public IFileGalleryDialogService? CascadedGalleryDialog { get; set; }

    private IFileGalleryDialogService? _galleryDialog;
    private bool _galleryAvailable;
    private bool _showUrlField;

    private IFileGalleryDialogService GalleryDialog =>
        CascadedGalleryDialog ?? LazyGetRequiredService(ref _galleryDialog);

    private string PreviewCssClass => PreviewSize switch
    {
        BrandAssetPreviewSize.Favicon => "brand-asset-field__preview--favicon",
        BrandAssetPreviewSize.Background => "brand-asset-field__preview--background",
        _ => "brand-asset-field__preview--logo"
    };

    private string RootCssClass => PreviewSize switch
    {
        BrandAssetPreviewSize.Favicon => "brand-asset-field--favicon",
        BrandAssetPreviewSize.Background => "brand-asset-field--background",
        _ => "brand-asset-field--logo"
    };

    /// <summary>
    /// Bridges the text field's <c>EventCallback&lt;string?&gt;</c> to <see cref="OnTextChanged"/>.
    /// </summary>
    public EventCallback<string?> ValueChangedInvoker =>
        EventCallback.Factory.Create<string?>(this, OnTextChanged);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        var available = GalleryDialog.IsHostRegistered;
        if (available != _galleryAvailable)
        {
            _galleryAvailable = available;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task PickFromGalleryAsync()
    {
        if (!GalleryDialog.IsHostRegistered)
        {
            await Notify.WarnAsync(L["PickFromGalleryUnavailable"]);
            return;
        }

        var result = await GalleryDialog.ShowImageGalleryAsync();
        if (result is { Url: not null })
        {
            await ValueChanged.InvokeAsync(result.Url);
        }
    }

    private async Task OnTextChanged(string? value)
    {
        await ValueChanged.InvokeAsync(value);
    }

    private async Task ClearValue()
    {
        await ValueChanged.InvokeAsync(null);
    }

    private Task ToggleUrlFieldAsync()
    {
        _showUrlField = !_showUrlField;
        return Task.CompletedTask;
    }
}
