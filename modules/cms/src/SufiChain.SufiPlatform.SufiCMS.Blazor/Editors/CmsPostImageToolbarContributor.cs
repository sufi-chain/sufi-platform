using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiCMS.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;

/// <summary>
/// Replaces the rich-text URL image button on blog posts with CMS media (pick or upload).
/// </summary>
public sealed class CmsPostImageToolbarContributor : IEditorToolbarContributor
{
    public const string ScopeName = "cms-post";
    public const string ItemId = "cms-insert-image";

    private readonly IStringLocalizer<SufiCMSResource> _localizer;

    public CmsPostImageToolbarContributor(IStringLocalizer<SufiCMSResource> localizer)
    {
        _localizer = localizer;
    }

    public int Order => 50;

    public string? Scope => ScopeName;

    public SbEditorSurface Surfaces => SbEditorSurface.Toolbar;

    public Task ConfigureAsync(EditorToolbarContext context)
    {
        // The built-in image button asks for a raw URL. File Manager and the other global
        // contributors stay off this toolbar so the post editor keeps its current actions.
        context.HiddenItemIds.Add("image");
        context.HiddenItemIds.Add("file-manager-image");
        context.HiddenItemIds.Add("file-manager-file");
        context.HiddenItemIds.Add("font");
        context.HiddenItemIds.Add("ask-ai");

        var label = _localizer["CmsEditor:InsertImage"].Value;
        context.Items.Add(new EditorToolbarItem
        {
            Id = ItemId,
            Group = "insert",
            Order = 1,
            IconName = "image",
            Label = label,
            Tooltip = label,
            Surfaces = Surfaces,
            OnClickAsync = action =>
            {
                var insert = action.ServiceProvider.GetService<CmsPostImageInsertService>();
                return insert == null ? Task.CompletedTask : insert.RequestAsync();
            }
        });

        return Task.CompletedTask;
    }
}
