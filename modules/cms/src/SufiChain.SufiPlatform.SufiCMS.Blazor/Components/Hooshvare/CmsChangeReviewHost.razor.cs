using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;
using SufiChain.SufiPlatform.SufiCMS.Pages;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>
/// Shows the visual review on CMS pages that are not already editing that page: site settings, onboarding,
/// SEO, analytics, and engagement, and a page editor when the proposal targets a different page.
/// </summary>
public partial class CmsChangeReviewHost : CMSComponentBase, IDisposable
{
    [Inject] protected CmsStyleReviewSession Review { get; set; } = default!;
    [Inject] protected IPageAppService PageAppService { get; set; } = default!;

    private CmsPreviewStage? _stage;
    private Guid? _previewPageId;
    private Guid? _resolvedFor;
    private bool _resolved;
    private bool _apply;

    protected override void OnInitialized() => Review.Changed += OnReviewChanged;

    private void OnReviewChanged() => _ = InvokeAsync(RefreshAsync);

    private async Task RefreshAsync()
    {
        if (Review.Current == null || Review.CanvasClaimed)
        {
            _apply = false;
            await InvokeAsync(StateHasChanged);
            return;
        }

        if (_resolvedFor != Review.Current.ActionId)
        {
            _resolvedFor = Review.Current.ActionId;
            _resolved = false;
            _previewPageId = await ResolvePageAsync(Review.Current);
            _resolved = true;
        }

        _apply = _previewPageId != null;
        await InvokeAsync(StateHasChanged);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!_apply || _stage == null || Review.Current == null || Review.CanvasClaimed)
        {
            return;
        }

        _apply = false;
        await _stage.ApplyReviewAsync(CmsStyleReviewPreview.Build(
            Review.Current, Review.ShowingAfter, Review.ShowHover, Review.PageIndex));
    }

    private async Task<Guid?> ResolvePageAsync(CmsStyleReview review)
    {
        if (review.PageId is Guid pageId)
        {
            return pageId;
        }

        var list = await PageAppService.GetListAsync(new GetPagesInput
        {
            Kind = PageKind.Page,
            MaxResultCount = 50
        });
        var home = list.Items.FirstOrDefault(p => string.Equals(p.Slug, CMSConsts.HomeSlug, StringComparison.OrdinalIgnoreCase))
                   ?? list.Items.FirstOrDefault();
        return home?.Id;
    }

    public void Dispose() => Review.Changed -= OnReviewChanged;
}
