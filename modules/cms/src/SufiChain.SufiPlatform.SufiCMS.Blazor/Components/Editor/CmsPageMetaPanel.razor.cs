using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.Tags.Tags;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>Page settings drawer: general fields, cover, navigation, SEO for the current culture and post tags.</summary>
public partial class CmsPageMetaPanel : CMSComponentBase
{
    [Inject] protected IPageAppService PageAppService { get; set; } = default!;
    [Inject] protected ICmsPageTagAppService TagAppService { get; set; } = default!;

    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter, EditorRequired] public PageDto? Page { get; set; }
    [Parameter, EditorRequired] public PageVariantDto? Variant { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public bool CanPublish { get; set; } = true;
    [Parameter] public EventCallback OnSaved { get; set; }
    [Parameter] public EventCallback<bool> DirtyChanged { get; set; }

    private UpdatePageDto _page = new();
    private string _loadedTitle = string.Empty;
    private string? _loadedExcerpt;
    private Guid? _loadedCoverImageFileId;
    private string _loadedSlug = string.Empty;
    private string? _loadedMetaTitle;
    private string? _loadedMetaDescription;
    private string? _loadedCanonicalUrl;
    private bool _loadedNoIndex;
    private bool _loadedShowBreadcrumb;
    private string _title = string.Empty;
    private string? _excerpt;
    private Guid? _coverImageFileId;
    private UpdatePageSeoDto _seo = new();
    private IReadOnlyList<TagDto> _tags = Array.Empty<TagDto>();
    private List<PageListItemDto> _templates = [];
    private bool _saving;
    private bool _wasOpen;
    private string _tab = "general";

    private bool IsPost => Page?.Kind == PageKind.Post;
    private bool CanUseTemplate => Page?.Kind is PageKind.Page or PageKind.Post;

    private string SerpTitle => string.IsNullOrWhiteSpace(_seo.MetaTitle) ? _title : _seo.MetaTitle!;
    private string SerpDescription => string.IsNullOrWhiteSpace(_seo.MetaDescription) ? _excerpt ?? string.Empty : _seo.MetaDescription!;

    protected override async Task OnParametersSetAsync()
    {
        if (Open && !_wasOpen && Page != null && Variant != null)
        {
            Reset();
            await LoadLookupsAsync();
        }

        _wasOpen = Open;
    }

    private void Reset()
    {
        _page = new UpdatePageDto
        {
            Slug = Page!.Slug,
            TemplateId = Page.TemplateId,
            AuthorUserId = Page.AuthorUserId,
            ShowInNavigation = Page.ShowInNavigation,
            NavigationOrder = Page.NavigationOrder,
            ShowBreadcrumb = Page.ShowBreadcrumb,
            IsSectionTemplate = Page.IsSectionTemplate
        };
        _loadedShowBreadcrumb = Page.ShowBreadcrumb;
        _title = _loadedTitle = CmsSeedTitles.Localize(L, Variant!.Title);
        _excerpt = _loadedExcerpt = Variant.Excerpt;
        _coverImageFileId = _loadedCoverImageFileId = Variant.CoverImageFileId;
        _loadedSlug = Page.Slug;
        _seo = new UpdatePageSeoDto
        {
            Culture = Variant.Culture,
            MetaTitle = Variant.MetaTitle,
            MetaDescription = Variant.MetaDescription,
            OgImageFileId = Variant.OgImageFileId,
            CanonicalUrl = Variant.CanonicalUrl,
            NoIndex = Variant.NoIndex
        };
        _loadedMetaTitle = Variant.MetaTitle;
        _loadedMetaDescription = Variant.MetaDescription;
        _loadedCanonicalUrl = Variant.CanonicalUrl;
        _loadedNoIndex = Variant.NoIndex;
        _tab = "general";
    }

    private bool IsDirty => CmsPageMetaDirty.IsDirty(
        _title, _excerpt, _coverImageFileId, _page.Slug, _seo.MetaTitle, _seo.MetaDescription, _seo.CanonicalUrl, _seo.NoIndex,
        _loadedTitle, _loadedExcerpt, _loadedCoverImageFileId, _loadedSlug, _loadedMetaTitle, _loadedMetaDescription, _loadedCanonicalUrl, _loadedNoIndex,
        _page.ShowBreadcrumb, _loadedShowBreadcrumb);

    private Task NotifyDirtyAsync() => DirtyChanged.InvokeAsync(IsDirty);

    private Task OnTitleChanged(string? value) => SetFieldAsync(() => _title = value ?? string.Empty);

    private Task OnSlugChanged(string? value) => SetFieldAsync(() => _page.Slug = value ?? string.Empty);

    private Task OnExcerptChanged(string? value) => SetFieldAsync(() => _excerpt = value);

    private async Task SetFieldAsync(Action assign)
    {
        assign();
        await DirtyChanged.InvokeAsync(IsDirty);
    }

    private Task OnDrawerOpenChanged(bool open) => open ? Task.CompletedTask : RequestCloseAsync();

    private async Task RequestCloseAsync()
    {
        if (IsDirty && !await Message.ConfirmAsync(L["CmsMeta:DiscardConfirm"]))
        {
            return;
        }

        await OpenChanged.InvokeAsync(false);
        await DirtyChanged.InvokeAsync(false);
    }

    private async Task LoadLookupsAsync()
    {
        try
        {
            if (CanUseTemplate)
            {
                var templates = await PageAppService.GetListAsync(new GetPagesInput { Kind = PageKind.Template, MaxResultCount = 100 });
                _templates = templates.Items.ToList();
            }

            _tags = IsPost ? await TagAppService.GetTagsAsync(Page!.Id) : Array.Empty<TagDto>();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    private async Task<IEnumerable<TagDto>> SearchTagsAsync(string filter) =>
        await TagAppService.SearchAsync(new SearchCmsPageTagsInput { Filter = filter });

    private async Task<TagDto?> CreateTagAsync(string name) =>
        await TagAppService.CreateTagAsync(new CreateCmsPageTagDto { Name = name });

    private async Task SaveAsync()
    {
        if (Page == null || Variant == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_title) || string.IsNullOrWhiteSpace(_page.Slug))
        {
            await Message.WarnAsync(L["CmsPages:TitleAndSlugRequired"]);
            return;
        }

        _saving = true;
        try
        {
            await PageAppService.UpdateAsync(Page.Id, _page);

            if (_title != Variant.Title || _excerpt != Variant.Excerpt || _coverImageFileId != Variant.CoverImageFileId)
            {
                await PageAppService.SaveDraftAsync(Page.Id, new SavePageDraftDto
                {
                    Culture = Variant.Culture,
                    Title = _title.Trim(),
                    Excerpt = string.IsNullOrWhiteSpace(_excerpt) ? null : _excerpt.Trim(),
                    CoverImageFileId = _coverImageFileId,
                    Html = Variant.DraftHtml,
                    Css = Variant.DraftCss,
                    Js = Variant.DraftJs,
                    Source = PageRevisionSource.Manual
                });
            }

            await PageAppService.UpdateSeoAsync(Page.Id, _seo);

            if (IsPost)
            {
                await TagAppService.SyncTagsAsync(Page.Id, new SyncCmsPageTagsInput { TagIds = _tags.Select(t => t.Id).ToList() });
            }

            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await DirtyChanged.InvokeAsync(false);
            await OnSaved.InvokeAsync();
            await OpenChanged.InvokeAsync(false);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _saving = false;
        }
    }
}
