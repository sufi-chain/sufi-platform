using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// Page, post, template and partial editor. Pages are edited visually in the draft preview (inline text, images,
/// section toolbar) with SiteBuilder; posts use the rich text editor with Writer. Every save is a draft; publishing
/// is explicit.
/// </summary>
public partial class CmsPageEditorPage : CMSComponentBase, IAsyncDisposable
{
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan AutosaveDelay = TimeSpan.FromMilliseconds(1500);

    [Inject] protected IPageAppService PageAppService { get; set; } = default!;
    [Inject] protected ICmsInlineEditAppService InlineEditAppService { get; set; } = default!;
    [Inject] protected ICmsReviewAppService ReviewAppService { get; set; } = default!;
    [Inject] protected ICmsPreviewShareAppService PreviewShareAppService { get; set; } = default!;
    [Inject] protected ISiteSettingsAppService SiteSettingsAppService { get; set; } = default!;
    [Inject] protected CmsHooshvareConversationFactory ConversationFactory { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;
    [Inject] protected CmsStyleReviewSession ChangeReview { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected CmsPostImageInsertService PostImages { get; set; } = default!;

    [Parameter] public Guid Id { get; set; }
    [SupplyParameterFromQuery(Name = "culture")] public string? CultureQuery { get; set; }

    private bool _metaDirty;

    protected bool LeaveLocked => _metaDirty || State is SaveState.Unsaved or SaveState.Saving or SaveState.Failed;

    private Task OnMetaDirtyAsync(bool dirty)
    {
        _metaDirty = dirty;
        return InvokeAsync(StateHasChanged);
    }

    protected async Task BackToListAsync()
    {
        await FlushAutosaveAsync();
        if (State == SaveState.Failed && !await Message.ConfirmAsync(L["CmsEditor:LeaveConfirm"]))
        {
            return;
        }

        Navigation.NavigateTo(Page == null ? CmsUi.PagesRoute : CmsUi.ListRoute(Page.Kind, Page.IsSectionTemplate));
    }

    protected enum SaveState { Saved, Unsaved, Saving, Failed }
    protected enum ReviewAction { Request, Approve, RequestChanges }

    protected PageDto? Page { get; private set; }
    protected PageVariantDto? Variant { get; private set; }
    protected SiteSettingsDto? Site { get; private set; }
    protected string Culture { get; private set; } = string.Empty;
    protected List<PageSectionOutlineDto> Outline { get; private set; } = [];
    protected CmsPreviewDevice Device { get; set; } = CmsPreviewDevice.Desktop;

    protected static string DeviceIcon(CmsPreviewDevice device) => device switch
    {
        CmsPreviewDevice.Mobile => "smartphone",
        CmsPreviewDevice.Tablet => "tablet",
        _ => "monitor",
    };

    protected bool CanEdit { get; private set; }
    protected bool CanPublish { get; private set; }
    protected bool CanReview { get; private set; }
    protected bool CanEditScripts { get; private set; }
    protected bool CanCreate { get; private set; }
    protected bool CanGenerateImages { get; private set; }
    protected PageEditLockDto? Lock { get; private set; }

    protected SaveState State { get; private set; } = SaveState.Saved;
    protected DateTime? LastSavedAt { get; private set; }
    protected List<CmsStyleGuardIssueDto> StyleWarnings { get; private set; } = [];

    private CmsPreviewStage? _stage;
    private CmsEditorWorkspace? _workspace;
    private SbRichTextEditor? _richEditor;
    private CmsHooshvareConversation? _siteBuilder;
    private CmsHooshvareConversation? _writer;
    private string _assistantKey = SufiCMSHooshvareKeys.SiteBuilder;

    private string? _selectedSectionId;
    private string? _selectedElementId;
    private string? _selectedOuterHtml;

    private string _postHtml = string.Empty;
    private CancellationTokenSource? _autosaveCts;
    private readonly CmsPostSaveCoordinator _postSaves = new();
    private bool _postPreview;
    private Timer? _heartbeat;
    private Guid _loadedId;
    private bool _busy;

    private bool _metaOpen;
    private bool _revisionsOpen;
    private bool _codeOpen;
    private bool _galleryOpen;
    private string? _galleryAfterSectionId;
    private bool _imageOpen;
    private bool _insertImageOpen;
    private CmsEditorMessage? _imageTarget;
    private bool _saveTemplateOpen;
    private SaveAsSectionTemplateDto _templateInput = new();
    private bool _scheduleOpen;
    private DateOnly? _scheduleDate;
    private TimeOnly? _scheduleTime;
    private DateOnly? _expiryDate;
    private bool _translateOpen;
    private string? _translateTarget;
    private bool _translateWithWriter = true;
    private string? _pendingTranslateTarget;
    private bool _reviewOpen;
    private ReviewAction _reviewAction;
    private string? _reviewNote;
    private bool _warningsOpen;
    private bool _moreOpen;
    private bool _deviceMenuOpen;
    private bool _offerContentReview;
    private bool _applyChangeReview;
    private Guid _contentReviewId;
    private Dictionary<string, (string Html, string? Css, string? Js)> _beforeTurn = new(StringComparer.OrdinalIgnoreCase);

    protected bool OwnsChangeReview =>
        ChangeReview.Current is { } review && (review.PageId == null || review.PageId == Id);

    protected bool IsPost => Page?.Kind == PageKind.Post;
    protected bool IsLockedByOther => Lock is { Acquired: false };
    protected bool SharedHostTemplate =>
        Page != null && CmsEditorPageLookup.IsHostSectionTemplateForTenant(
            Page.IsSectionTemplate,
            Page.TenantId,
            Page.Variants.Count,
            CurrentTenant.Id);

    protected bool ReadOnly => !CanEdit || SharedHostTemplate || Lock?.Acquired != true;
    protected bool HasMultipleCultures => (Site?.EnabledCultures.Count ?? 0) > 1;

    protected CmsHooshvareConversation? ActiveConversation =>
        _assistantKey == SufiCMSHooshvareKeys.Writer ? _writer : _siteBuilder;

    protected string ActiveAssistantTitle =>
        _assistantKey == SufiCMSHooshvareKeys.Writer ? L["CmsHooshvare:Writer"] : L["CmsHooshvare:SiteBuilder"];

    protected IReadOnlyList<string> ActiveShortcuts =>
        _assistantKey == SufiCMSHooshvareKeys.Writer
            ? CmsHooshvareShortcuts.For(SufiCMSHooshvareKeys.Writer, L)
            : CmsHooshvareShortcuts.For(SufiCMSHooshvareKeys.SiteBuilder, L,
                SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.AddSection,
                SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.ImproveSection);

    protected IEnumerable<CmsCultureDto> MissingCultures =>
        Site?.EnabledCultures.Where(c => Page?.Variants.All(v => !string.Equals(v.Culture, c.Name, StringComparison.OrdinalIgnoreCase)) ?? false)
        ?? Enumerable.Empty<CmsCultureDto>();

    private IDisposable? _globalLauncher;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        _globalLauncher = AiLauncherSuppression.Begin(ScopedServices);
        ChangeReview.Changed += OnChangeReviewChanged;
        ChangeReview.Discarded += OnProposalDiscarded;
        PostImages.InsertRequested += OpenInsertImageAsync;
        ApplyEditorChrome();
    }

    protected override async Task OnInitializedAsync()
    {
        CanEdit = await IsGrantedAsync(CMSPermissions.Pages.Edit);
        CanPublish = await IsGrantedAsync(CMSPermissions.Pages.Publish);
        CanReview = await IsGrantedAsync(CMSPermissions.Pages.Review);
        CanEditScripts = await IsGrantedAsync(CMSPermissions.Pages.EditScripts);
        CanCreate = await IsGrantedAsync(CMSPermissions.Pages.Create);
        CanGenerateImages = await IsGrantedAsync(CMSPermissions.Media.Generate);

        _siteBuilder = ConversationFactory.Create(SufiCMSHooshvareKeys.SiteBuilder);
        _writer = ConversationFactory.Create(SufiCMSHooshvareKeys.Writer);
        _siteBuilder.ActionResolved += OnActionResolvedAsync;
        _writer.ActionResolved += OnActionResolvedAsync;

        try
        {
            Site = await SiteSettingsAppService.GetAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (Id == _loadedId)
        {
            return;
        }

        await ReleaseLockAsync();
        _loadedId = Id;
        _siteBuilder?.BindPage(Id);
        _writer?.BindPage(Id);
        await LoadAsync(CultureQuery);
        _assistantKey = await ChooseRestoredAssistantKeyAsync();
        await RestorePendingProposalsAsync();

        if (CanEdit && Page != null && !SharedHostTemplate)
        {
            await AcquireLockAsync(takeOver: false);
            _heartbeat ??= new Timer(_ => _ = InvokeAsync(HeartbeatAsync), null, HeartbeatInterval, HeartbeatInterval);
        }
    }

    private async Task<string> ChooseRestoredAssistantKeyAsync()
    {
        if (_writer == null || _siteBuilder == null)
        {
            return IsPost ? SufiCMSHooshvareKeys.Writer : SufiCMSHooshvareKeys.SiteBuilder;
        }

        DateTime? writerActivity = null;
        DateTime? siteBuilderActivity = null;
        try
        {
            writerActivity = await _writer.FindLatestActivityAsync();
            siteBuilderActivity = await _siteBuilder.FindLatestActivityAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "CMS Hooshvare persisted session could not choose the assistant. PageId={PageId}", Id);
        }

        return CmsHooshvareAssistantChoice.Choose(IsPost, writerActivity, siteBuilderActivity);
    }

    /// <summary>
    /// sufi-chain#340: a reload mid-turn lost the chat and its cards. Show this user's open proposals for the page
    /// again in the active assistant, so a reloaded turn can still be accepted or rejected.
    /// </summary>
    private async Task RestorePendingProposalsAsync()
    {
        if (Page == null || !CanEdit || SharedHostTemplate || ActiveConversation is not { } conversation)
        {
            return;
        }

        try
        {
            await conversation.RestorePendingActionsAsync(Id, L["CmsHooshvare:PendingRestored"]);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "CMS Hooshvare open proposals could not be restored. PageId={PageId}", Id);
        }
    }

    private async Task LoadAsync(string? preferredCulture)
    {
        IsLoading = true;
        try
        {
            Page = await PageAppService.GetAsync(Id);
            var culture = CmsEditorPageLookup.SelectEditorCulture(
                Page.Variants.Select(variant => variant.Culture).ToList(),
                Page.DefaultCulture,
                preferredCulture,
                Culture) ?? Page.DefaultCulture;
            await SelectCultureAsync(culture, updateUrl: false);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private PageVariantDto? FindVariant(string culture) =>
        Page?.Variants.FirstOrDefault(v => string.Equals(v.Culture, culture, StringComparison.OrdinalIgnoreCase));

    private async Task SelectCultureAsync(string culture, bool updateUrl)
    {
        Culture = culture;
        Variant = FindVariant(culture);
        _postHtml = Variant?.DraftHtml ?? string.Empty;
        ClearSelection();
        StyleWarnings = [];
        State = SaveState.Saved;
        LastSavedAt = Variant?.DraftUpdatedAt;
        await LoadOutlineAsync();

        if (updateUrl)
        {
            Navigation.NavigateTo($"{CurrentEditorUrl(Id)}?culture={Uri.EscapeDataString(culture)}", replace: true);
        }

        ApplyEditorChrome();
    }

    private string CurrentEditorUrl(Guid id)
    {
        var path = new Uri(Navigation.Uri).AbsolutePath;
        if (path.Contains("/section-templates/", StringComparison.OrdinalIgnoreCase))
        {
            return CmsUi.SectionTemplateEditor(id);
        }

        if (path.StartsWith("/panel/admin/", StringComparison.OrdinalIgnoreCase))
        {
            return CmsUi.PageEditor(id);
        }

        return CmsUi.WorkplacePageEditor(id);
    }

    /// <summary>
    /// Page and post editors live at /panel/cms/pages/{id} (/panel/cms/content/{id} is an alias). Template and partial editors stay at /panel/admin/cms/content/{id}.
    /// Neither address is a menu URL, so the shell would otherwise title the crumb from that id.
    /// </summary>
    private void ApplyEditorChrome()
    {
        var listKey = ListMenuLocalizationKey;
        var listText = L[listKey].Value;
        var listUrl = Page == null ? CmsUi.PagesRoute : CmsUi.ListRoute(Page.Kind, Page.IsSectionTemplate);
        var title = Page != null && Variant != null
            ? CmsSeedTitles.Localize(L, Variant.Title)
            : listText;
        var includeDocument = Page != null && Variant != null;

        // The layout publishes Module / list / document. The list link and the document
        // name are the page tail; the menu supplies the SufiCMS group.
        (PageLayout as IPageTrail).SetTail(
            includeDocument
                ? [new BreadcrumbItem(listText, listUrl), new BreadcrumbItem(title)]
                : [new BreadcrumbItem(listText, listUrl)]);

        if (!string.Equals(PageLayout.Title, title, StringComparison.Ordinal))
        {
            PageLayout.Title = title;
        }
    }

    private string ListMenuLocalizationKey => Page?.Kind switch
    {
        PageKind.Post => "Menu:SufiCMS.Posts",
        PageKind.Template => "Menu:SufiCMS.Templates",
        PageKind.Partial when Page.IsSectionTemplate => "Menu:SufiCMS.SectionTemplates",
        PageKind.Partial => "Menu:SufiCMS.Partials",
        _ => "Menu:SufiCMS.Pages"
    };

    private async Task LoadOutlineAsync()
    {
        Outline = IsPost || Variant == null ? [] : await PageAppService.GetOutlineAsync(Id, Culture);
    }

    /// <summary>Reloads the draft after changes made outside the editor surface (Hooshvare turns, confirmed actions, restores).</summary>
    protected async Task ReloadDraftAsync()
    {
        try
        {
            var cultureBefore = Culture;
            var htmlBefore = Variant?.DraftHtml ?? string.Empty;
            var cssBefore = Variant?.DraftCss ?? string.Empty;
            var jsBefore = Variant?.DraftJs ?? string.Empty;
            Page = await PageAppService.GetAsync(Id);
            var target = _pendingTranslateTarget != null && FindVariant(_pendingTranslateTarget) != null ? _pendingTranslateTarget : Culture;
            _pendingTranslateTarget = null;
            var previousHtml = _postHtml;
            await SelectCultureAsync(target, updateUrl: target != Culture);

            if (IsPost && _richEditor != null && !_postPreview && _postHtml != previousHtml)
            {
                await _richEditor.SetDocumentAsync(_postHtml, SbContentFormat.Html);
            }

            var draftUnchanged = string.Equals(cultureBefore, Culture, StringComparison.OrdinalIgnoreCase)
                && string.Equals(htmlBefore, Variant?.DraftHtml ?? string.Empty, StringComparison.Ordinal)
                && string.Equals(cssBefore, Variant?.DraftCss ?? string.Empty, StringComparison.Ordinal)
                && string.Equals(jsBefore, Variant?.DraftJs ?? string.Empty, StringComparison.Ordinal);
            if (_stage != null && !draftUnchanged)
            {
                await _stage.ReloadAsync();
            }

            await OfferContentReviewAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }

        await InvokeAsync(StateHasChanged);
    }

    private void RememberDraftBeforeTurn()
    {
        if (ChangeReview.Current?.ActionId == _contentReviewId)
        {
            ChangeReview.Dismiss(_contentReviewId);
        }

        if (Page == null)
        {
            _offerContentReview = false;
            return;
        }

        _beforeTurn = Page.Variants.ToDictionary(
            v => v.Culture,
            v => (v.DraftHtml, v.DraftCss, v.DraftJs),
            StringComparer.OrdinalIgnoreCase);
        _offerContentReview = true;
    }

    private async Task OfferContentReviewAsync()
    {
        if (!_offerContentReview || Page == null)
        {
            return;
        }

        _offerContentReview = false;
        var changed = Page.Variants.Where(ChangedDuringTurn).ToList();
        if (changed.Count == 0)
        {
            return;
        }

        var variant = changed.FirstOrDefault(v => string.Equals(v.Culture, Culture, StringComparison.OrdinalIgnoreCase)) ?? changed[0];
        if (!string.Equals(variant.Culture, Culture, StringComparison.OrdinalIgnoreCase))
        {
            await SelectCultureAsync(variant.Culture, updateUrl: true);
        }

        _beforeTurn.TryGetValue(variant.Culture, out var previous);
        var htmlChanged = !string.Equals(previous.Html ?? string.Empty, variant.DraftHtml, StringComparison.Ordinal);
        var cssChanged = !string.Equals(previous.Css ?? string.Empty, variant.DraftCss ?? string.Empty, StringComparison.Ordinal);
        var jsChanged = !string.Equals(previous.Js ?? string.Empty, variant.DraftJs ?? string.Empty, StringComparison.Ordinal);
        var sentences = new List<string>();
        if (htmlChanged)
        {
            sentences.Add(L["CmsReview:ContentChanged"]);
        }

        if (cssChanged)
        {
            sentences.Add(L["CmsReview:StyleChanged"]);
        }

        if (jsChanged)
        {
            sentences.Add(L["CmsReview:ScriptChanged"]);
        }

        if (sentences.Count == 0)
        {
            sentences.Add(L["CmsReview:ContentChanged"]);
        }

        sentences.Add(L["CmsReview:Decide"]);
        _contentReviewId = Guid.NewGuid();
        var html = previous.Html ?? string.Empty;
        var css = previous.Css;
        var js = previous.Js;
        ChangeReview.Present(new CmsStyleReview
        {
            ActionId = _contentReviewId,
            Summary = string.Join(" ", sentences),
            AppliesToPage = true,
            PageId = Id,
            Culture = variant.Culture,
            LoadedDocumentIsProposal = true,
            IsPendingAction = false,
            Previous = new CmsStyleReviewSide
            {
                Html = htmlChanged ? html : null,
                PageCss = cssChanged ? css ?? string.Empty : null,
                PageJs = jsChanged ? js ?? string.Empty : null
            },
            Proposed = jsChanged
                ? new CmsStyleReviewSide { PageJs = variant.DraftJs ?? string.Empty }
                : null,
            KeepAsync = KeepContentReviewAsync,
            DiscardAsync = () => DiscardContentReviewAsync(html, css, js)
        });
    }

    private bool ChangedDuringTurn(PageVariantDto variant)
    {
        if (!_beforeTurn.TryGetValue(variant.Culture, out var before))
        {
            return !string.IsNullOrWhiteSpace(variant.DraftHtml)
                || !string.IsNullOrWhiteSpace(variant.DraftCss)
                || !string.IsNullOrWhiteSpace(variant.DraftJs);
        }

        return !string.Equals(before.Html, variant.DraftHtml, StringComparison.Ordinal)
            || !string.Equals(before.Css ?? string.Empty, variant.DraftCss ?? string.Empty, StringComparison.Ordinal)
            || !string.Equals(before.Js ?? string.Empty, variant.DraftJs ?? string.Empty, StringComparison.Ordinal);
    }

    private Task KeepContentReviewAsync()
    {
        ChangeReview.Dismiss(_contentReviewId);
        return Task.CompletedTask;
    }

    private async Task DiscardContentReviewAsync(string html, string? css, string? js)
    {
        ChangeReview.SetBusy(true);
        try
        {
            if (!await SaveDraftAsync(html, css, js))
            {
                return;
            }

            _postHtml = html;
            ChangeReview.Dismiss(_contentReviewId);
            if (_stage != null)
            {
                await _stage.ReloadAsync();
            }
        }
        finally
        {
            ChangeReview.SetBusy(false);
        }
    }

    private void OnProposalDiscarded(Guid actionId)
    {
        _writer?.ClearDiscardedProposal(actionId);
        _siteBuilder?.ClearDiscardedProposal(actionId);
        _applyChangeReview = true;
        _ = InvokeAsync(StateHasChanged);
    }

    private void OnChangeReviewChanged()
    {
        if (OwnsChangeReview)
        {
            ChangeReview.ClaimCanvas();
        }
        else
        {
            ChangeReview.ReleaseCanvas();
        }

        _applyChangeReview = true;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        ApplyEditorChrome();
        await base.OnAfterRenderAsync(firstRender);
        if (!_applyChangeReview || _stage == null)
        {
            return;
        }

        _applyChangeReview = false;
        if (ChangeReview.Current == null || !OwnsChangeReview)
        {
            await _stage.ApplyReviewAsync(null);
            return;
        }

        await _stage.ApplyReviewAsync(CmsStyleReviewPreview.Build(
            ChangeReview.Current, ChangeReview.ShowingAfter, ChangeReview.ShowHover, ChangeReview.PageIndex));
    }

    private Task OnActionResolvedAsync(CmsPendingActionDto action) => InvokeAsync(ReloadDraftAsync);

    private async Task HeartbeatAsync()
    {
        if (Lock?.Acquired != true)
        {
            return;
        }

        try
        {
            Lock = await PageAppService.AcquireLockAsync(Id);
            if (!Lock.Acquired)
            {
                await InvokeAsync(StateHasChanged);
            }
        }
        catch
        {
            // The next heartbeat retries; a lost lock is reported by the next save.
        }
    }

    protected async Task AcquireLockAsync(bool takeOver)
    {
        try
        {
            Lock = await PageAppService.AcquireLockAsync(Id, takeOver);
            if (takeOver && Lock.Acquired)
            {
                await ReloadDraftAsync();
            }
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    private async Task ReleaseLockAsync()
    {
        if (Lock?.Acquired == true && _loadedId != Guid.Empty)
        {
            try
            {
                await PageAppService.ReleaseLockAsync(_loadedId);
            }
            catch
            {
                // Locks expire on their own.
            }
        }

        Lock = null;
    }

    protected async Task OnCultureChangedAsync(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture) || culture == Culture)
        {
            return;
        }

        await FlushAutosaveAsync();
        await SelectCultureAsync(culture, updateUrl: true);
        if (IsPost && _richEditor != null)
        {
            await _richEditor.SetDocumentAsync(_postHtml, SbContentFormat.Html);
        }
    }

    // ----- Hooshvare -----

    protected void SelectAssistant(string key)
    {
        if (key == SufiCMSHooshvareKeys.SiteBuilder && IsPost)
        {
            return;
        }

        _assistantKey = key;
    }

    protected async Task<IDictionary<string, string>> BuildHooshvareContextAsync()
    {
        await FlushAutosaveAsync();
        RememberDraftBeforeTurn();

        var context = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [SufiCMSHooshvareKeys.Context.Surface] = SufiCMSHooshvareKeys.Context.Surfaces.PageEditor,
            [SufiCMSHooshvareKeys.Context.PageId] = Id.ToString("D"),
            [SufiCMSHooshvareKeys.Context.Culture] = Culture
        };
        if (!string.IsNullOrWhiteSpace(Variant?.Title))
        {
            context["pageTitle"] = Variant.Title;
        }

        if (Page != null)
        {
            context[SufiCMSHooshvareKeys.Context.PageKind] = Page.Kind.ToString();
        }

        var outline = await GetTurnOutlineAsync();
        if (outline.Count > 0)
        {
            context[SufiCMSHooshvareKeys.Context.SectionOutline] = JsonSerializer.Serialize(
                outline.Select(o => new { o.SectionId, o.Tag, o.Heading, o.Blocks }));
        }

        AddIfPresent(context, SufiCMSHooshvareKeys.Context.SelectedSectionId, _selectedSectionId);
        AddIfPresent(context, SufiCMSHooshvareKeys.Context.SelectedElementId, _selectedElementId);
        AddIfPresent(context, SufiCMSHooshvareKeys.Context.SelectedOuterHtml, _selectedOuterHtml);
        if (!string.IsNullOrWhiteSpace(_selectedElementId))
        {
            context[SufiCMSHooshvareKeys.Context.SelectedElementInstruction] = ElementEditInstruction(Culture);
        }

        if (IsPost && _richEditor != null && !_postPreview)
        {
            var selection = await _richEditor.GetSelectionAsync();
            AddIfPresent(context, SufiCMSHooshvareKeys.Context.SelectedHtml, selection.Text);
        }

        if (_pendingTranslateTarget != null)
        {
            context[SufiCMSHooshvareKeys.Context.Operation] = "translate";
            context[SufiCMSHooshvareKeys.Context.TargetCulture] = _pendingTranslateTarget;
        }

        return context;
    }

    /// <summary>
    /// Section outline sent with a turn. Posts do not show an outline in the editor, but the Writer still needs
    /// their section ids to patch a selected passage and to name sections by heading (#340).
    /// </summary>
    private async Task<IReadOnlyList<PageSectionOutlineDto>> GetTurnOutlineAsync()
    {
        if (!IsPost || Variant == null)
        {
            return Outline;
        }

        try
        {
            return await PageAppService.GetOutlineAsync(Id, Culture);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Post outline for the Writer turn could not be read. PageId={PageId}", Id);
            return [];
        }
    }

    /// <summary>
    /// The Translate chip opens the language dialog instead of sending its text, so the turn carries
    /// operation=translate and the target culture (#340).
    /// </summary>
    protected Task<bool> HandleShortcutAsync(string prompt)
    {
        if (_assistantKey == SufiCMSHooshvareKeys.Writer
            && string.Equals(prompt, L["CmsHooshvare:Shortcut:Writer:Translate"].Value, StringComparison.Ordinal))
        {
            OpenTranslate();
            StateHasChanged();
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    private static void AddIfPresent(IDictionary<string, string> context, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            context[key] = value;
        }
    }

    private string? SelectionChipText
    {
        get
        {
            var plain = PlainText(_selectedOuterHtml);
            if (!string.IsNullOrWhiteSpace(plain))
            {
                return plain.Length <= 48 ? plain : plain[..48] + "…";
            }

            return _selectedElementId ?? _selectedSectionId;
        }
    }

    private static string ElementEditInstruction(string? culture)
    {
        if (culture != null && culture.StartsWith("fa", StringComparison.OrdinalIgnoreCase))
        {
            return "فقط واژه‌های همین عنصر پیوست‌شده را بازنویسی کن و در همین نوبت cms.patch_page_section را فراخوانی کن. نپرس کدام متن یا متن تازه چه باشد. HTML و شناسه را در پاسخ تکرار نکن. فقط فارسی روان بنویس.";
        }

        if (culture != null && culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
        {
            return "أعد صياغة كلمات هذا العنصر المرفق فقط واستدعِ cms.patch_page_section في هذا الدور. لا تسأل أي نص أو ماذا تكون الصياغة الجديدة. لا تكرر HTML أو المعرف في الرد. اكتب عربية سليمة فقط.";
        }

        if (culture != null && culture.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return "Reescribe solo las palabras de este elemento adjunto y llama a cms.patch_page_section en este turno. No preguntes qué texto ni cuál debe ser la nueva redacción. No repitas HTML ni ids en la respuesta. Escribe solo español natural.";
        }

        return "Rewrite only this attached element's words and call cms.patch_page_section in this turn. Do not ask which text or what the new wording should be. Do not repeat HTML or ids in the reply. Write only natural sentences.";
    }

    private static string? PlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var text = Regex.Replace(html, "<[^>]+>", " ");
        text = WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private void ClearSelection()
    {
        _selectedSectionId = null;
        _selectedElementId = null;
        _selectedOuterHtml = null;
    }

    private async Task AskAssistantAsync(string key, string prompt)
    {
        SelectAssistant(key);
        StateHasChanged();
        if (_workspace != null)
        {
            await _workspace.SendPromptAsync(prompt);
        }
    }

    // ----- Inline edit bridge -----

    protected async Task OnEditorMessageAsync(CmsEditorMessage message)
    {
        if (message.OuterHtmlOmitted || message.HtmlOmitted || message.SrcOmitted)
        {
            await Message.WarnAsync(L["CmsEditor:PayloadTooLarge"]);
        }

        switch (message.Type)
        {
            case CmsEditorMessage.Ready:
                if (_stage != null)
                {
                    await _stage.ReplayReviewAsync();
                }

                return;
            case CmsEditorMessage.Select:
            case CmsEditorMessage.Ask:
                _selectedSectionId = message.SectionId;
                _selectedElementId = message.ElementId;
                _selectedOuterHtml = message.OuterHtmlOmitted ? null : message.OuterHtml;
                if (message.Type == CmsEditorMessage.Ask)
                {
                    SelectAssistant(SufiCMSHooshvareKeys.SiteBuilder);
                    await Notify.InfoAsync(L["CmsEditor:SelectionReady"]);
                    await ChangeReview.RequestChangeAsync();
                }
                break;
            case CmsEditorMessage.Text when !ReadOnly && message.ElementId != null:
                await RunInlineAsync(() => InlineEditAppService.PatchElementAsync(new PatchElementDto
                {
                    PageId = Id,
                    Culture = Culture,
                    ElementId = message.ElementId,
                    InnerHtml = message.Html ?? string.Empty
                }), reloadStage: false);
                break;
            case CmsEditorMessage.Image when message.ElementId != null && !message.SrcOmitted:
                _imageTarget = message;
                _imageOpen = true;
                break;
            case CmsEditorMessage.Section when !ReadOnly && message.SectionId != null:
                await RunSectionActionAsync(message.SectionId, message.Action);
                break;
            case CmsEditorMessage.Insert when !ReadOnly:
                OpenGallery(message.AfterSectionId);
                break;
            case CmsEditorMessage.SaveTemplate when !ReadOnly && message.SectionId != null:
                OpenSaveTemplate(message.SectionId);
                break;
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task RunSectionActionAsync(string sectionId, string? actionName)
    {
        if (!Enum.TryParse<CmsSectionActionType>(actionName, out var action) || action == CmsSectionActionType.InsertFromTemplate)
        {
            return;
        }

        if (action == CmsSectionActionType.Delete && !await Message.ConfirmAsync(L["CmsEditor:DeleteSectionConfirm"]))
        {
            return;
        }

        await RunInlineAsync(() => InlineEditAppService.SectionActionAsync(new SectionActionDto
        {
            PageId = Id,
            Culture = Culture,
            SectionId = sectionId,
            Action = action
        }), reloadStage: true);
    }

    private async Task RunInlineAsync(Func<Task<InlineEditResultDto>> operation, bool reloadStage)
    {
        State = SaveState.Saving;
        StateHasChanged();
        try
        {
            var result = await operation();
            if (Variant != null)
            {
                Variant.DraftHtml = result.Html;
                Variant.DraftUpdatedAt = result.DraftUpdatedAt;
                Variant.HasUnpublishedChanges = true;
            }

            StyleWarnings = result.StyleWarnings;
            State = SaveState.Saved;
            LastSavedAt = DateTime.Now;
            await LoadOutlineAsync();
            if (reloadStage && _stage != null)
            {
                await _stage.ReloadAsync();
            }
        }
        catch (Exception exception)
        {
            State = SaveState.Failed;
            await HandleErrorAsync(exception);
            if (_stage != null)
            {
                await _stage.ReloadAsync();
            }
        }
    }

    protected void OpenGallery(string? afterSectionId)
    {
        _galleryAfterSectionId = afterSectionId ?? Outline.LastOrDefault()?.SectionId;
        _galleryOpen = true;
    }

    protected async Task InsertTemplateAsync(SectionTemplateDto template)
    {
        if (_galleryAfterSectionId != null)
        {
            await RunInlineAsync(() => InlineEditAppService.SectionActionAsync(new SectionActionDto
            {
                PageId = Id,
                Culture = Culture,
                SectionId = _galleryAfterSectionId,
                Action = CmsSectionActionType.InsertFromTemplate,
                TemplatePageId = template.Id
            }), reloadStage: true);
        }
        else
        {
            await RunInlineAsync(() => InlineEditAppService.PatchSectionAsync(new PatchSectionDto
            {
                PageId = Id,
                Culture = Culture,
                Html = template.Html,
                Source = PageRevisionSource.Manual
            }), reloadStage: true);
        }
    }

    protected Task AskForSectionAsync(string description) =>
        AskAssistantAsync(SufiCMSHooshvareKeys.SiteBuilder,
            string.Format(L["CmsEditor:AddSectionPrompt"], description, _galleryAfterSectionId ?? L["CmsEditor:EndOfPage"]));

    protected async Task ApplyImageAsync(CmsImageChange change)
    {
        _busy = true;
        try
        {
            await RunInlineAsync(() => InlineEditAppService.PatchImageAsync(new PatchImageDto
            {
                PageId = Id,
                Culture = Culture,
                ElementId = change.ElementId,
                FileId = change.FileId,
                Alt = change.Alt
            }), reloadStage: true);
            _imageOpen = State != SaveState.Saved;
        }
        finally
        {
            _busy = false;
        }
    }

    protected Task AskForImageAsync(string prompt) => AskAssistantAsync(SufiCMSHooshvareKeys.SiteBuilder, prompt);

    private void OpenSaveTemplate(string sectionId)
    {
        var heading = Outline.FirstOrDefault(o => o.SectionId == sectionId)?.Heading;
        _templateInput = new SaveAsSectionTemplateDto
        {
            Culture = Culture,
            SectionId = sectionId,
            Title = heading ?? sectionId,
            Slug = CmsUi.Slugify($"{Page?.Slug}-{heading ?? sectionId}")
        };
        _saveTemplateOpen = true;
    }

    protected async Task SaveTemplateAsync()
    {
        _busy = true;
        try
        {
            await PageAppService.SaveAsSectionTemplateAsync(Id, _templateInput);
            _saveTemplateOpen = false;
            await Message.SuccessAsync(L["CmsEditor:TemplateSaved"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }

    // ----- Post editing -----

    private Task OpenInsertImageAsync()
    {
        if (ReadOnly || !IsPost)
        {
            return Task.CompletedTask;
        }

        _insertImageOpen = true;
        return InvokeAsync(StateHasChanged);
    }

    protected async Task InsertPostImageAsync(CmsInsertedImage image)
    {
        if (_richEditor == null || string.IsNullOrWhiteSpace(image.Url))
        {
            return;
        }

        await _richEditor.InsertImageAsync(image.Url, image.Alt);
    }

    protected void OnPostHtmlChanged(string? html)
    {
        var incoming = html ?? string.Empty;
        if (!_postSaves.ShouldScheduleAutosave(incoming, Variant?.DraftHtml, ReadOnly || Variant == null))
        {
            _postHtml = Variant?.DraftHtml ?? incoming;
            return;
        }

        _postHtml = incoming;
        State = SaveState.Unsaved;
        var scheduledEpoch = _postSaves.Epoch;
        var previousAutosave = Interlocked.Exchange(ref _autosaveCts, new CancellationTokenSource());
        DisposeCancellationSource(previousAutosave);
        var token = _autosaveCts.Token;
        _ = Task.Delay(AutosaveDelay, token).ContinueWith(
            _ =>
            {
                if (!_postSaves.ShouldRun(scheduledEpoch))
                {
                    return;
                }

                _ = InvokeAsync(() => SavePostAsync(scheduledEpoch));
            },
            token,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
    }

    private async Task FlushAutosaveAsync()
    {
        if (State == SaveState.Unsaved)
        {
            var autosaveCts = Interlocked.Exchange(ref _autosaveCts, null);
            DisposeCancellationSource(autosaveCts);
            await SavePostAsync(_postSaves.Epoch);
        }
    }

    private async Task SavePostAsync(int scheduledEpoch)
    {
        using (await _postSaves.EnterWriteAsync())
        {
            if (!_postSaves.ShouldRun(scheduledEpoch) || Variant == null || ReadOnly || _postHtml == Variant.DraftHtml)
            {
                return;
            }

            await SaveDraftAsync(_postHtml, Variant.DraftCss, Variant.DraftJs);
        }
    }

    private async Task<bool> SaveDraftAsync(string html, string? css, string? js)
    {
        if (Variant == null)
        {
            return false;
        }

        State = SaveState.Saving;
        StateHasChanged();
        try
        {
            var assetsChanged = !string.Equals(Variant.DraftCss ?? string.Empty, css ?? string.Empty, StringComparison.Ordinal)
                                || !string.Equals(Variant.DraftJs ?? string.Empty, js ?? string.Empty, StringComparison.Ordinal);
            var result = await PageAppService.SaveDraftAsync(Id, new SavePageDraftDto
            {
                Culture = Culture,
                Title = Variant.Title,
                Excerpt = Variant.Excerpt,
                CoverImageFileId = Variant.CoverImageFileId,
                Html = html,
                Css = css,
                Js = js,
                Source = PageRevisionSource.Manual
            });

            if (assetsChanged)
            {
                Page = await PageAppService.GetAsync(Id);
                Variant = FindVariant(Culture) ?? result.Variant;
            }
            else
            {
                var index = Page!.Variants.FindIndex(v => v.Id == result.Variant.Id);
                if (index >= 0)
                {
                    Page.Variants[index] = result.Variant;
                }

                Variant = result.Variant;
            }
            StyleWarnings = result.StyleWarnings;
            State = SaveState.Saved;
            LastSavedAt = DateTime.Now;
            return true;
        }
        catch (Exception exception)
        {
            State = SaveState.Failed;
            await HandleErrorAsync(exception);
            return false;
        }
        finally
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task TogglePostPreviewAsync()
    {
        await FlushAutosaveAsync();
        _postPreview = !_postPreview;
    }

    protected async Task SaveCodeAsync(CmsCodeValues values)
    {
        _busy = true;
        _postSaves.CancelPendingRichAutosave();
        var autosaveCts = Interlocked.Exchange(ref _autosaveCts, null);
        DisposeCancellationSource(autosaveCts);
        try
        {
            using (await _postSaves.EnterWriteAsync())
            {
                if (await SaveDraftAsync(values.Html, values.Css, values.Js))
                {
                    _postHtml = Variant?.DraftHtml ?? values.Html;
                    await LoadOutlineAsync();
                    if (_stage != null)
                    {
                        await _stage.ReloadAsync();
                    }

                    if (IsPost && _richEditor != null && !_postPreview)
                    {
                        _postSaves.ExpectSetDocumentEcho();
                        await _richEditor.SetDocumentAsync(_postHtml, SbContentFormat.Html);
                    }
                }
            }
        }
        finally
        {
            _busy = false;
        }
    }

    // ----- Publishing, review, sharing -----

    protected Task ReloadAfterPublishReviewAsync() => LoadAsync(Culture);

    protected async Task PublishAsync()
    {
        await FlushAutosaveAsync();
        if (!await Message.ConfirmAsync(string.Format(L["CmsEditor:PublishConfirm"], Culture)))
        {
            return;
        }

        await RunPageActionAsync(() => PageAppService.PublishAsync(Id, new PublishPageDto { Culture = Culture }), L["CmsEditor:Published"]);
    }

    protected async Task UnpublishAsync()
    {
        if (await Message.ConfirmAsync(L["CmsEditor:UnpublishConfirm"]))
        {
            await RunPageActionAsync(() => PageAppService.UnpublishAsync(Id), L["CmsEditor:Unpublished"]);
        }
    }

    protected void OpenSchedule()
    {
        var scheduled = Page?.ScheduledAt?.ToLocalTime() ?? DateTime.Now.AddDays(1);
        _scheduleDate = DateOnly.FromDateTime(scheduled);
        _scheduleTime = TimeOnly.FromDateTime(scheduled);
        _expiryDate = Page?.ExpiresAt is { } expires ? DateOnly.FromDateTime(expires.ToLocalTime()) : null;
        _scheduleOpen = true;
    }

    protected async Task ScheduleAsync()
    {
        if (_scheduleDate is not { } date)
        {
            return;
        }

        var publishAt = date.ToDateTime(_scheduleTime ?? TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
        var expiresAt = _expiryDate?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Local).ToUniversalTime();
        await FlushAutosaveAsync();
        await RunPageActionAsync(() => PageAppService.ScheduleAsync(Id, new SchedulePageDto { PublishAt = publishAt, ExpiresAt = expiresAt }), L["CmsEditor:Scheduled"]);
        _scheduleOpen = false;
    }

    protected Task ClearScheduleAsync() =>
        RunPageActionAsync(() => PageAppService.ClearScheduleAsync(Id), L["CmsEditor:ScheduleCleared"]);

    private async Task RunPageActionAsync(Func<Task<PageDto>> action, string successMessage)
    {
        _busy = true;
        try
        {
            Page = await action();
            Variant = FindVariant(Culture);
            await Message.SuccessAsync(successMessage);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }

    protected void OpenReview(ReviewAction action)
    {
        _reviewAction = action;
        _reviewNote = null;
        _reviewOpen = true;
    }

    protected async Task SubmitReviewAsync()
    {
        await FlushAutosaveAsync();
        var input = new PageReviewActionDto { PageId = Id, Culture = Culture, Note = string.IsNullOrWhiteSpace(_reviewNote) ? null : _reviewNote.Trim() };
        _busy = true;
        try
        {
            switch (_reviewAction)
            {
                case ReviewAction.Approve:
                    await ReviewAppService.ApproveAsync(input);
                    break;
                case ReviewAction.RequestChanges:
                    await ReviewAppService.RequestChangesAsync(input);
                    break;
                default:
                    await ReviewAppService.RequestReviewAsync(input);
                    break;
            }

            _reviewOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            Page = await PageAppService.GetAsync(Id);
            Variant = FindVariant(Culture);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task CopyShareLinkAsync()
    {
        try
        {
            await FlushAutosaveAsync();
            var link = await PreviewShareAppService.CreateAsync(new CreatePreviewShareDto { PageId = Id, Culture = Culture });
            var url = CmsPreviewShareUrl.IsAbsolute(link.Url) ? link.Url : Navigation.ToAbsoluteUri(link.Url).ToString();
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", url);
            await Message.SuccessAsync(string.Format(L["CmsEditor:ShareCopied"], FormatZoned(link.ExpiresAt, "g")));
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected string? LiveUrl =>
        Page != null && Variant?.IsPublished == true && Site != null
            ? CmsPreviewShareUrl.OnPublicOrigin(CmsUrls.Page(Page.Kind, Page.Slug, Culture, Site.DefaultCulture), Site.PublicHosts)
            : null;

    // ----- Translation -----

    protected void OpenTranslate()
    {
        _translateTarget = MissingCultures.FirstOrDefault()?.Name
            ?? Site?.EnabledCultures.FirstOrDefault(c => !string.Equals(c.Name, Culture, StringComparison.OrdinalIgnoreCase))?.Name;
        _translateWithWriter = true;
        _translateOpen = true;
    }

    protected async Task TranslateAsync()
    {
        if (string.IsNullOrWhiteSpace(_translateTarget) || Page == null)
        {
            return;
        }

        var source = Culture;
        var target = _translateTarget;
        _busy = true;
        try
        {
            await FlushAutosaveAsync();
            if (FindVariant(target) == null)
            {
                Page = await PageAppService.AddVariantAsync(Id, new AddPageVariantDto { Culture = target, CopyFromCulture = source });
            }

            _translateOpen = false;
            if (_translateWithWriter)
            {
                _pendingTranslateTarget = target;
                await AskAssistantAsync(SufiCMSHooshvareKeys.Writer, string.Format(L["CmsEditor:TranslatePrompt"], source, target));
            }
            else
            {
                await SelectCultureAsync(target, updateUrl: true);
            }
        }
        catch (Exception exception)
        {
            _pendingTranslateTarget = null;
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }

    protected string SaveStateText => _metaDirty && State == SaveState.Saved
        ? L["CmsEditor:Unsaved"]
        : State switch
        {
            SaveState.Saving => L["CmsEditor:Saving"],
            SaveState.Unsaved => L["CmsEditor:Unsaved"],
            SaveState.Failed => L["CmsEditor:SaveFailed"],
            _ => LastSavedAt is { } at ? string.Format(L["CmsEditor:SavedAt"], FormatZoned(at, "g")) : L["CmsEditor:Saved"]
        };

    protected SbColor SaveStateColor => _metaDirty && State == SaveState.Saved
        ? SbColor.Warning
        : State switch
        {
            SaveState.Failed => SbColor.Danger,
            SaveState.Unsaved or SaveState.Saving => SbColor.Warning,
            _ => SbColor.Muted
        };

    public async ValueTask DisposeAsync()
    {
        _globalLauncher?.Dispose();
        var autosaveCts = Interlocked.Exchange(ref _autosaveCts, null);
        DisposeCancellationSource(autosaveCts);
        if (_heartbeat != null)
        {
            await _heartbeat.DisposeAsync();
        }

        if (_siteBuilder != null)
        {
            _siteBuilder.ActionResolved -= OnActionResolvedAsync;
        }

        if (_writer != null)
        {
            _writer.ActionResolved -= OnActionResolvedAsync;
        }

        PostImages.InsertRequested -= OpenInsertImageAsync;
        ChangeReview.Discarded -= OnProposalDiscarded;
        ChangeReview.Changed -= OnChangeReviewChanged;
        if (OwnsChangeReview)
        {
            ChangeReview.ReleaseCanvas();
        }

        await ReleaseLockAsync();
    }
}
