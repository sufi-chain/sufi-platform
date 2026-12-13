using System;
using System.Linq;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>
/// One page inside a proposal (a site draft or import). The preview shows its content when selected.
/// </summary>
public sealed class CmsStyleReviewPage
{
    public string Title { get; init; } = string.Empty;
    public string? Html { get; init; }
    public string? Css { get; init; }
    public string? Js { get; init; }
}

/// <summary>
/// One side of a visual review. A null slot leaves that part of the loaded preview alone.
/// An empty string clears it.
/// </summary>
public sealed class CmsStyleReviewSide
{
    public string? Html { get; init; }
    public string? PageCss { get; init; }
    public string? PageJs { get; init; }
    public string? SiteCss { get; init; }
    public string? SiteJs { get; init; }
    public string? TokenCss { get; init; }
}

/// <summary>
/// A style, content, or script change waiting on a CMS page. The chat card and the preview share it.
/// </summary>
public sealed class CmsStyleReview
{
    public Guid ActionId { get; init; }
    public string Summary { get; init; } = string.Empty;
    public bool AppliesToPage { get; init; }
    public Guid? PageId { get; init; }
    public string? Culture { get; init; }

    /// <summary>True when the loaded preview already shows the proposal, so Before is the side to inject.</summary>
    public bool LoadedDocumentIsProposal { get; init; }

    /// <summary>False for a draft the assistant already saved and the editor can still undo.</summary>
    public bool IsPendingAction { get; init; } = true;

    public CmsStyleReviewSide? Proposed { get; init; }
    public CmsStyleReviewSide? Previous { get; init; }
    public IReadOnlyList<CmsStyleReviewPage> Pages { get; init; } = Array.Empty<CmsStyleReviewPage>();

    public Func<Task>? KeepAsync { get; init; }
    public Func<Task>? DiscardAsync { get; init; }
}

/// <summary>
/// Holds the active visual review for this Blazor circuit. The page editor claims the open preview;
/// every other CMS page renders its own preview while the canvas is unclaimed.
/// </summary>
public sealed class CmsStyleReviewSession : IScopedDependency
{
    private bool _canvasClaimed;

    public CmsStyleReview? Current { get; private set; }
    public bool ShowingAfter { get; private set; } = true;
    public bool ShowHover { get; private set; }
    public bool IsBusy { get; private set; }
    public int PageIndex { get; private set; }
    public bool CanvasClaimed => _canvasClaimed;

    public event Action? Changed;
    public event Func<Task>? ChangeRequested;

    /// <summary>Raised after Discard so the preview and the pending banner clear without a remount.</summary>
    public event Action<Guid>? Discarded;

    public void Present(CmsStyleReview review)
    {
        if (Current is { IsPendingAction: true } && !review.IsPendingAction)
        {
            return;
        }

        var sameProposal = Current?.ActionId == review.ActionId;
        Current = review;
        if (!sameProposal)
        {
            ShowingAfter = true;
            ShowHover = false;
            IsBusy = false;
            PageIndex = 0;
        }
        else if (PageIndex >= review.Pages.Count)
        {
            PageIndex = 0;
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Discard from the Before/After bar. A pending proposal is rejected by the caller, then the overlay
    /// is cleared. A rejected action is not presented again.
    /// </summary>
    public async Task DiscardCurrentAsync(Func<Guid, Task> rejectPendingAction)
    {
        var current = Current;
        if (current == null || rejectPendingAction == null)
        {
            return;
        }

        var actionId = current.ActionId;
        if (!current.IsPendingAction)
        {
            if (current.DiscardAsync != null)
            {
                await current.DiscardAsync();
            }

            Discarded?.Invoke(actionId);
            return;
        }

        SetBusy(true);
        try
        {
            await rejectPendingAction(actionId);
            Dismiss(actionId);
            Discarded?.Invoke(actionId);
        }
        finally
        {
            SetBusy(false);
        }
    }

    public void Dismiss(Guid actionId)
    {
        if (Current?.ActionId != actionId)
        {
            return;
        }

        Current = null;
        IsBusy = false;
        ShowingAfter = true;
        ShowHover = false;
        PageIndex = 0;
        Changed?.Invoke();
    }

    public void SetPageIndex(int index)
    {
        var count = Current?.Pages.Count ?? 0;
        if (count == 0 || index < 0 || index >= count || index == PageIndex)
        {
            return;
        }

        PageIndex = index;
        Changed?.Invoke();
    }

    public void SetShowingAfter(bool value)
    {
        if (ShowingAfter == value)
        {
            return;
        }

        ShowingAfter = value;
        if (!value)
        {
            ShowHover = false;
        }

        Changed?.Invoke();
    }

    public void SetShowHover(bool value)
    {
        if (ShowHover == value || !ShowingAfter)
        {
            return;
        }

        ShowHover = value;
        Changed?.Invoke();
    }

    public void SetBusy(bool busy)
    {
        if (IsBusy == busy)
        {
            return;
        }

        IsBusy = busy;
        Changed?.Invoke();
    }

    public void ClaimCanvas()
    {
        if (_canvasClaimed)
        {
            return;
        }

        _canvasClaimed = true;
        Changed?.Invoke();
    }

    public void ReleaseCanvas()
    {
        if (!_canvasClaimed)
        {
            return;
        }

        _canvasClaimed = false;
        Changed?.Invoke();
    }

    public async Task RequestChangeAsync()
    {
        if (ChangeRequested == null)
        {
            return;
        }

        foreach (var handler in ChangeRequested.GetInvocationList().Cast<Func<Task>>())
        {
            await handler();
        }
    }
}

internal static class CmsStyleReviewCss
{
    public static string? TokenCss(string? designTokensJson)
    {
        if (designTokensJson == null)
        {
            return null;
        }

        var tag = CmsPublicHead.BuildTokenStyle(designTokensJson);
        const string open = "<style data-cms-tokens>";
        const string close = "</style>";
        if (tag.StartsWith(open, StringComparison.Ordinal) && tag.EndsWith(close, StringComparison.Ordinal))
        {
            return tag[open.Length..^close.Length];
        }

        return ":root{}";
    }
}

/// <summary>Message posted into a draft preview to show one side of a review.</summary>
public sealed class CmsPreviewOverride
{
    public bool Active { get; set; }
    public bool ForceHover { get; set; }
    public string? Html { get; set; }
    public string? PageCss { get; set; }
    public string? SiteCss { get; set; }
    public string? TokenCss { get; set; }
    public string? PageJs { get; set; }
    public string? SiteJs { get; set; }
}

internal static class CmsStyleReviewPreview
{
    public static CmsPreviewOverride Build(CmsStyleReview review, bool showingAfter, bool showHover, int pageIndex)
    {
        var showLoaded = showingAfter == review.LoadedDocumentIsProposal;
        if (showLoaded)
        {
            var injectScripts = review.LoadedDocumentIsProposal
                && (review.Proposed?.PageJs != null || review.Proposed?.SiteJs != null);
            return new CmsPreviewOverride
            {
                Active = injectScripts,
                ForceHover = showingAfter && showHover,
                PageJs = injectScripts ? review.Proposed?.PageJs : null,
                SiteJs = injectScripts ? review.Proposed?.SiteJs : null
            };
        }

        var side = showingAfter ? review.Proposed : review.Previous;
        CmsStyleReviewPage? page = review.Pages.Count > 0 && pageIndex >= 0 && pageIndex < review.Pages.Count
            ? review.Pages[pageIndex]
            : null;

        return new CmsPreviewOverride
        {
            Active = true,
            ForceHover = showingAfter && showHover,
            Html = (page?.Html ?? side?.Html) is { } reviewHtml ? CmsFormBlockBinder.ToPreviewHtml(reviewHtml) : null,
            PageCss = page?.Css ?? side?.PageCss,
            PageJs = page?.Js ?? side?.PageJs,
            SiteCss = side?.SiteCss,
            SiteJs = side?.SiteJs,
            TokenCss = side?.TokenCss
        };
    }
}
