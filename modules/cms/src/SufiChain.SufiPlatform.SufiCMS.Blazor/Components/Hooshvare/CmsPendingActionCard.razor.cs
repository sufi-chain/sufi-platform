using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Payloads = SufiChain.SufiPlatform.SufiCMS.PendingActions.CmsPendingActionPayloads;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>
/// Confirmation card for one pending action. Nothing runs until the user confirms here; for uploads the file is
/// chosen and uploaded by the user inside the card before Confirm is enabled.
/// </summary>
public partial class CmsPendingActionCard : CMSComponentBase, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected static readonly IReadOnlyList<string> ImageSizes = ["1024x1024", "1536x1024", "1024x1536"];

    [Inject] protected ICmsPendingActionAppService PendingActionAppService { get; set; } = default!;
    [Inject] protected ISiteSettingsAppService SiteSettingsAppService { get; set; } = default!;
    [Inject] protected IPageAppService PageAppService { get; set; } = default!;
    [Inject] protected CmsStyleReviewSession Review { get; set; } = default!;

    [Parameter, EditorRequired] public Guid ActionId { get; set; }
    [Parameter] public CmsHooshvareConversation? Conversation { get; set; }
    [Parameter] public Guid? EditorPageId { get; set; }

    protected bool HideForOtherPage =>
        _action != null && !CmsHooshvareConversation.ShowsOnEditorPage(_action.PageId, EditorPageId);

    private CmsPendingActionDto? _action;
    private SiteSettingsDto? _site;
    private string? _loadError;
    private string? _error;
    private bool _busy;
    private FileItemDto? _uploadedFile;

    private Payloads.Upload _upload = new();
    private Payloads.GenerateImage _generate = new();
    private Payloads.PromoteAttachment _promote = new();
    private Payloads.StyleChange _style = new();
    private string _pageCss = string.Empty;
    private Payloads.SiteDraft _siteDraft = new();
    private Payloads.ImportSite _import = new();
    private Payloads.Redirect _redirect = new();
    private Payloads.SectionPatch _section = new();
    private string _pageHtml = string.Empty;

    protected bool IsExpired =>
        _action is { Status: CmsPendingActionStatus.Pending } && _action.ExpiresAt <= DateTime.UtcNow;

    protected bool IsPending => _action is { Status: CmsPendingActionStatus.Pending } && !IsExpired;

    protected CmsPendingActionStatus EffectiveStatus =>
        IsExpired ? CmsPendingActionStatus.Expired : _action?.Status ?? CmsPendingActionStatus.Pending;

    protected bool CanConfirm => _action?.Kind switch
    {
        CmsPendingActionKind.Upload => _uploadedFile != null,
        CmsPendingActionKind.GenerateImage => !string.IsNullOrWhiteSpace(_generate.Prompt),
        _ => true
    };

    protected SbColor StatusColor => EffectiveStatus switch
    {
        CmsPendingActionStatus.Confirmed => SbColor.Success,
        CmsPendingActionStatus.Rejected => SbColor.Muted,
        CmsPendingActionStatus.Expired => SbColor.Muted,
        CmsPendingActionStatus.Failed => SbColor.Danger,
        _ => SbColor.Warning
    };

    protected string? ResultText => _action?.Kind == CmsPendingActionKind.PublishPage
        ? _action.Status switch
        {
            CmsPendingActionStatus.Confirmed => L["PendingAction:Published"],
            CmsPendingActionStatus.Rejected => L["PendingAction:PublishRejected"],
            _ => null
        }
        : _action?.Status == CmsPendingActionStatus.Confirmed ? L["PendingAction:Done"] : null;

    protected bool IsVisualReview => IsPending && _action?.Kind switch
    {
        CmsPendingActionKind.StyleChange => _style.Css != null || _style.DesignTokens != null,
        CmsPendingActionKind.SiteDraft => _siteDraft.Css != null || _siteDraft.DesignTokens != null || _siteDraft.Pages.Any(p => !string.IsNullOrWhiteSpace(p.Html) || !string.IsNullOrWhiteSpace(p.Css)),
        CmsPendingActionKind.ImportSite => _import.Pages.Any(p => !string.IsNullOrWhiteSpace(p.Html) || !string.IsNullOrWhiteSpace(p.Css)),
        CmsPendingActionKind.SectionPatch => CmsSectionPatchReview.ShouldShow(_action.Status, !string.IsNullOrWhiteSpace(_section.Html)),
        _ => false
    };

    protected string CardTitle =>
        _action?.Kind == CmsPendingActionKind.StyleChange && _style.AppliesToPage
            ? L["CmsReview:PageStyleTitle"]
            : L[$"PendingAction:Kind:{_action?.Kind}"];

    private Guid? _publishedReviewId;

    protected override async Task OnParametersSetAsync()
    {
        if (_action?.Id == ActionId)
        {
            return;
        }

        try
        {
            SetAction(await PendingActionAppService.GetAsync(ActionId));
            if (_action!.Kind is CmsPendingActionKind.StyleChange or CmsPendingActionKind.SiteDraft)
            {
                _site = await SiteSettingsAppService.GetAsync();
            }

            if (_action.PageId.HasValue && _action.Kind is CmsPendingActionKind.StyleChange or CmsPendingActionKind.SectionPatch)
            {
                var page = await PageAppService.GetAsync(_action.PageId.Value);
                var culture = string.IsNullOrWhiteSpace(_action.Culture) ? page.DefaultCulture : _action.Culture;
                var variant = page.Variants.FirstOrDefault(v => string.Equals(v.Culture, culture, StringComparison.OrdinalIgnoreCase));
                if (_action.Kind == CmsPendingActionKind.StyleChange && _style.AppliesToPage)
                {
                    _pageCss = variant?.DraftCss ?? string.Empty;
                }

                if (_action.Kind == CmsPendingActionKind.SectionPatch)
                {
                    _pageHtml = variant?.DraftHtml ?? string.Empty;
                }
            }

            SyncReview();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Loading CMS pending action {ActionId} failed.", ActionId);
            _loadError = L["PendingAction:LoadFailed"];
        }
    }

    private void SetAction(CmsPendingActionDto action)
    {
        _action = action;
        switch (action.Kind)
        {
            case CmsPendingActionKind.Upload: _upload = Parse<Payloads.Upload>(action.PayloadJson); break;
            case CmsPendingActionKind.GenerateImage: _generate = Parse<Payloads.GenerateImage>(action.PayloadJson); break;
            case CmsPendingActionKind.PromoteAttachment: _promote = Parse<Payloads.PromoteAttachment>(action.PayloadJson); break;
            case CmsPendingActionKind.StyleChange: _style = Parse<Payloads.StyleChange>(action.PayloadJson); break;
            case CmsPendingActionKind.SiteDraft: _siteDraft = Parse<Payloads.SiteDraft>(action.PayloadJson); break;
            case CmsPendingActionKind.ImportSite: _import = Parse<Payloads.ImportSite>(action.PayloadJson); break;
            case CmsPendingActionKind.Redirect: _redirect = Parse<Payloads.Redirect>(action.PayloadJson); break;
            case CmsPendingActionKind.SectionPatch: _section = Parse<Payloads.SectionPatch>(action.PayloadJson); break;
        }
    }

    private static T Parse<T>(string? json) where T : new()
    {
        try
        {
            return JsonSerializer.Deserialize<T>(string.IsNullOrWhiteSpace(json) ? "{}" : json, JsonOptions) ?? new T();
        }
        catch (JsonException)
        {
            return new T();
        }
    }

    /// <summary>Only the fields the card lets the user edit are sent back; the server re-validates the shape.</summary>
    private string? BuildEditedPayload() => _action?.Kind switch
    {
        CmsPendingActionKind.GenerateImage => JsonSerializer.Serialize(_generate, JsonOptions),
        CmsPendingActionKind.PromoteAttachment => JsonSerializer.Serialize(_promote, JsonOptions),
        CmsPendingActionKind.StyleChange => JsonSerializer.Serialize(_style, JsonOptions),
        _ => null
    };

    private Task OnUploadCompletedAsync(List<FileItemDto> files)
    {
        _uploadedFile = files.FirstOrDefault();
        _error = null;
        return InvokeAsync(StateHasChanged);
    }

    private Task OnUploadErrorAsync(string error)
    {
        _error = error;
        return InvokeAsync(StateHasChanged);
    }

    private Task ConfirmAsync() => ResolveAsync(() => PendingActionAppService.ConfirmAsync(ActionId, new ConfirmCmsPendingActionDto
    {
        EditedPayloadJson = BuildEditedPayload(),
        UploadedFileId = _uploadedFile?.Id
    }));

    private Task RejectAsync() => ResolveAsync(() => PendingActionAppService.RejectAsync(ActionId));

    private async Task ResolveAsync(Func<Task<CmsPendingActionDto>> resolve)
    {
        if (_busy || !IsPending)
        {
            return;
        }

        _busy = true;
        _error = null;
        Review.SetBusy(true);
        try
        {
            var action = await resolve();
            SetAction(action);
            SyncReview();
            if (Conversation != null)
            {
                await Conversation.OnActionResolvedAsync(action);
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Resolving CMS pending action {ActionId} failed.", ActionId);
            _error = ex is Volo.Abp.IUserFriendlyException ? ex.Message : L["PendingAction:ResolveFailed"];
        }
        finally
        {
            _busy = false;
            Review.SetBusy(false);
        }
    }

    private void OnStyleCssChanged(string value)
    {
        _style.Css = value;
        SyncReview();
    }

    private void OnStyleTokensChanged(string value)
    {
        _style.DesignTokens = value;
        SyncReview();
    }

    private void SyncReview()
    {
        if (_action == null)
        {
            return;
        }

        if (!IsVisualReview)
        {
            if (Review.Current?.ActionId == _action.Id)
            {
                Review.Dismiss(_action.Id);
            }

            _publishedReviewId = null;
            return;
        }

        Review.Present(BuildReview());
        _publishedReviewId = _action.Id;
    }

    private CmsStyleReview BuildReview()
    {
        var summary = _action!.Summary;
        IReadOnlyList<CmsStyleReviewPage> pages = Array.Empty<CmsStyleReviewPage>();
        CmsStyleReviewSide? proposed = null;

        switch (_action.Kind)
        {
            case CmsPendingActionKind.StyleChange:
                summary = string.IsNullOrWhiteSpace(_style.Reason) ? summary : _style.Reason;
                proposed = new CmsStyleReviewSide
                {
                    PageCss = _style.AppliesToPage ? _style.Css : null,
                    SiteCss = _style.AppliesToPage ? null : _style.Css,
                    TokenCss = CmsStyleReviewCss.TokenCss(_style.DesignTokens)
                };
                break;
            case CmsPendingActionKind.SectionPatch:
                proposed = new CmsStyleReviewSide { Html = _section.Html };
                break;
            case CmsPendingActionKind.SiteDraft:
                pages = ToReviewPages(_siteDraft.Pages);
                proposed = new CmsStyleReviewSide
                {
                    SiteCss = _siteDraft.Css,
                    TokenCss = CmsStyleReviewCss.TokenCss(_siteDraft.DesignTokens)
                };
                break;
            case CmsPendingActionKind.ImportSite:
                pages = ToReviewPages(_import.Pages);
                break;
        }

        return new CmsStyleReview
        {
            ActionId = _action.Id,
            Summary = summary,
            AppliesToPage = _action.Kind == CmsPendingActionKind.SectionPatch
                || (_action.Kind == CmsPendingActionKind.StyleChange && _style.AppliesToPage),
            PageId = _action.PageId,
            Culture = _action.Culture,
            IsPendingAction = true,
            Pages = pages,
            Proposed = proposed,
            KeepAsync = ConfirmAsync,
            DiscardAsync = RejectAsync
        };
    }

    private static IReadOnlyList<CmsStyleReviewPage> ToReviewPages(IEnumerable<Payloads.SiteDraftPage> pages) =>
        pages.Where(p => !string.IsNullOrWhiteSpace(p.Html) || !string.IsNullOrWhiteSpace(p.Css))
            .Select(p => new CmsStyleReviewPage
            {
                Title = string.IsNullOrWhiteSpace(p.Title) ? p.Slug : p.Title,
                Html = p.Html,
                Css = p.Css
            })
            .ToList();

    public void Dispose()
    {
        if (_publishedReviewId is Guid id)
        {
            Review.Dismiss(id);
        }
    }
}
