using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Transfer;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Volo.Abp.Authorization;
using Volo.Abp.Content;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// Site-wide settings: design system, global CSS/JS, layout partials, cultures, delivery, webhooks and AI usage.
/// SiteBuilder proposes design changes from the side drawer; nothing is applied without the user's confirmation.
/// </summary>
public partial class CmsSitePage : CMSComponentBase
{
    private static readonly Regex SafeColor = new(
        @"^(#[0-9a-fA-F]{3,8}|(rgb|rgba|hsl|hsla|oklch|oklab|lab|lch)\([0-9a-zA-Z.,%\s/+-]{1,80}\))$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static readonly string[] WebhookEvents =
    [
        CmsWebhookEvents.PagePublished,
        CmsWebhookEvents.PageUnpublished,
        CmsWebhookEvents.PageDeleted
    ];

    [Inject] protected ISiteSettingsAppService SiteSettingsAppService { get; set; } = default!;
    [Inject] protected IBlogIndexAppService BlogIndexAppService { get; set; } = default!;
    [Inject] protected IMenuAppService MenuAppService { get; set; } = default!;
    [Inject] protected IPageAppService PageAppService { get; set; } = default!;
    [Inject] protected ICmsWebhookAppService WebhookAppService { get; set; } = default!;
    [Inject] protected ICmsSiteTransferAppService TransferAppService { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;

    protected record TokenSwatch(string Group, string Name, string Value, bool IsColor);

    protected SiteSettingsDto? Site { get; private set; }
    protected List<CmsCultureDto> AvailableCultures { get; private set; } = [];
    protected List<PageListItemDto> Partials { get; private set; } = [];
    protected List<PageListItemDto> StatusPages { get; private set; } = [];
    protected List<MenuListDto> Menus { get; private set; } = [];
    protected CmsAiUsageDto? Usage { get; private set; }
    protected List<CmsWebhookSubscriptionDto> Webhooks { get; private set; } = [];

    protected bool CanEditDesign { get; private set; }
    protected bool CanPublish { get; private set; }
    protected bool CanEditScripts { get; private set; }
    protected bool CanManageWebhooks { get; private set; }
    protected bool CanTransfer { get; private set; }

    protected string? ActiveTab { get; set; } = "design";

    private string _tokens = "{}";
    private string? _notes;
    private bool _allowPageStyles;
    private string? _tokensError;
    private List<TokenSwatch> _swatches = [];

    private string _css = string.Empty;
    private string _js = string.Empty;
    private readonly CmsSiteCodeSession _code = new();
    private SbCodeEditor? _cssEditor;
    private SbCodeEditor? _jsEditor;
    private bool _cssDirty;
    private bool _jsDirty;
    private List<string> _stylesheets = [];
    private List<string> _scripts = [];

    private Guid? _headerId;
    private Guid? _footerId;

    private string _defaultCulture = string.Empty;
    private HashSet<string> _enabledCultures = new(StringComparer.OrdinalIgnoreCase);

    private Guid? _navigationMenuId;
    private Guid? _notFoundId;
    private Guid? _errorId;
    private bool _cookieConsent;
    private List<string> _corsOrigins = [];
    private List<string> _publicHosts = [];
    private int _shareTtlHours = CMSConsts.DefaultSharePreviewTtlHours;

    private bool _busy;
    private bool _draftChecked;
    private bool _offerRestore;
    private string? _lastWrittenDraft;
    private SiteCodeSessionDraft? _storedDraft;
    private bool _revisionsOpen;
    private bool _assistantOpen;
    private CmsAssistantWidget? _assistant;

    private bool _webhookOpen;
    private Guid? _webhookEditId;
    private CreateUpdateCmsWebhookDto _webhookInput = new();
    private string? _webhookSecret;
    private bool _secretOpen;
    private bool _deliveriesOpen;
    private CmsWebhookSubscriptionDto? _deliveriesFor;
    private List<CmsWebhookDeliveryDto> _deliveries = [];

    protected string? MenuItemsHref =>
        _navigationMenuId is Guid id
            ? $"/panel/admin/menu-management/menus/{id:D}/items"
            : null;

    protected bool HasUnsavedCode =>
        Site != null
        && (_cssDirty
            || _jsDirty
            || !string.Equals(_css, Site.DraftCss ?? string.Empty, StringComparison.Ordinal)
            || !string.Equals(_js, Site.DraftJs ?? string.Empty, StringComparison.Ordinal)
            || !_stylesheets.SequenceEqual(Site.ExternalStylesheetUrls)
            || !_scripts.SequenceEqual(Site.ExternalScriptUrls));

    private Task OnCssDirtyAsync(bool dirty)
    {
        _cssDirty = dirty;
        _code.OnEditorDirty(css: true, dirty);
        return InvokeAsync(StateHasChanged);
    }

    private Task OnJsDirtyAsync(bool dirty)
    {
        _jsDirty = dirty;
        _code.OnEditorDirty(css: false, dirty);
        return InvokeAsync(StateHasChanged);
    }

    protected override async Task OnInitializedAsync()
    {
        var editDesign = IsGrantedAsync(CMSPermissions.SiteSettings.EditDesignSystem);
        var publish = IsGrantedAsync(CMSPermissions.Pages.Publish);
        var editScripts = IsGrantedAsync(CMSPermissions.Pages.EditScripts);
        var manageWebhooks = IsGrantedAsync(CMSPermissions.Webhooks.Default);
        var transfer = IsGrantedAsync(CMSPermissions.SiteTransfer.Default);
        await Task.WhenAll(editDesign, publish, editScripts, manageWebhooks, transfer);
        CanEditDesign = await editDesign;
        CanPublish = await publish;
        CanEditScripts = await editScripts;
        CanManageWebhooks = await manageWebhooks;
        CanTransfer = await transfer;
        await LoadAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (Site == null)
        {
            return;
        }

        if (!_draftChecked)
        {
            _draftChecked = true;
            await TryReadCodeDraftAsync();
            return;
        }

        if (CanEditDesign && HasUnsavedCode)
        {
            await TryWriteCodeDraftAsync();
        }
    }

    protected async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            // AI usage is optional chrome. Start it with the rest of the work, but never let
            // it gate the first paint of cultures/pages/menus/settings/webhooks.
            var usageTask = LoadAiUsageIsolatedAsync();

            var culturesTask = LoadOrDefaultAsync(
                () => SiteSettingsAppService.GetAvailableCulturesAsync(),
                []);
            var partialsTask = LoadOrDefaultAsync(() => ListPagesAsync(PageKind.Partial), []);
            var statusPagesTask = LoadOrDefaultAsync(() => ListPagesAsync(PageKind.Page), []);
            var menusTask = LoadOrDefaultAsync(ListMenusAsync, []);
            var settingsTask = LoadOrDefaultAsync<SiteSettingsDto?>(
                async () => await SiteSettingsAppService.GetAsync(),
                null);
            var webhooksTask = CanManageWebhooks
                ? LoadOrDefaultAsync(() => WebhookAppService.GetListAsync(), [])
                : Task.FromResult(new List<CmsWebhookSubscriptionDto>());
            var blogIndexTask = LoadOrDefaultAsync(
                () => BlogIndexAppService.GetAsync(),
                new List<BlogIndexCultureDto>());

            await Task.WhenAll(
                culturesTask,
                partialsTask,
                statusPagesTask,
                menusTask,
                settingsTask,
                webhooksTask,
                blogIndexTask);

            AvailableCultures = await culturesTask;
            Partials = await partialsTask;
            StatusPages = await statusPagesTask;
            Menus = await menusTask;
            Webhooks = await webhooksTask;

            var site = await settingsTask;
            if (site != null)
            {
                Bind(site);
            }

            BindBlogIndex(await blogIndexTask);

            Usage = await usageTask;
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

    private async Task<CmsAiUsageDto?> LoadAiUsageIsolatedAsync()
    {
        try
        {
            return await SiteSettingsAppService.GetAiUsageAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
            return null;
        }
    }

    private async Task<T> LoadOrDefaultAsync<T>(Func<Task<T>> load, T fallback)
    {
        try
        {
            return await load();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
            return fallback;
        }
    }

    private async Task<List<PageListItemDto>> ListPagesAsync(PageKind kind)
    {
        var result = await PageAppService.GetListAsync(new GetPagesInput { Kind = kind, MaxResultCount = 200 });
        return result.Items.OrderBy(p => p.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private async Task<List<MenuListDto>> ListMenusAsync()
    {
        try
        {
            var result = await MenuAppService.GetListAsync(new GetMenusInput
            {
                SkipCount = 0,
                MaxResultCount = 500
            });
            return result.Items
                .OrderBy(ResolveMenuLabel, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        catch (AbpAuthorizationException)
        {
            return [];
        }
    }

    private Guid? ResolveNavigationMenuId(Guid? saved)
    {
        if (saved is Guid id && (Menus.Count == 0 || Menus.Any(menu => menu.Id == id)))
        {
            return saved;
        }

        return Menus.FirstOrDefault(IsDefaultPublicMenu)?.Id ?? saved;
    }

    protected string MenuOptionText(MenuListDto menu)
    {
        var label = ResolveMenuLabel(menu);
        var duplicated = Menus.Count(item => string.Equals(ResolveMenuLabel(item), label, StringComparison.CurrentCultureIgnoreCase)) > 1;
        return duplicated && !string.IsNullOrWhiteSpace(menu.ContextType)
            ? $"{label} ({menu.ContextType})"
            : label;
    }

    private string ResolveMenuLabel(MenuListDto menu)
    {
        if (BusinessLocalizationHelper.IsBusinessLocalizationKey(menu.DisplayName))
        {
            BusinessLocalizationHelper.TryExtractSeededMenuKey(menu.DisplayName, out var menuKey);
            var resourceName = MenuLocalizationRegistry.GetResourceName(menuKey, menu.ContextType);
            var resolved = BusinessLocalizationHelper.ResolveText(
                StringLocalizerFactory,
                resourceName,
                menu.DisplayName,
                menu.Name);
            if (!string.IsNullOrWhiteSpace(resolved))
            {
                return resolved;
            }
        }
        else if (!string.IsNullOrWhiteSpace(menu.DisplayName))
        {
            return menu.DisplayName;
        }

        return string.IsNullOrWhiteSpace(menu.Name) ? menu.Id.ToString("D") : menu.Name;
    }

    private static bool IsDefaultPublicMenu(MenuListDto menu) =>
        menu.ContextId == null
        && string.Equals(menu.ContextType, CMSConsts.DefaultNavigationMenuContextType, StringComparison.OrdinalIgnoreCase)
        && string.Equals(menu.Name, CMSConsts.DefaultNavigationMenuName, StringComparison.OrdinalIgnoreCase);

    private void Bind(SiteSettingsDto site)
    {
        Site = site;
        _tokens = PrettyJson(site.DesignTokens);
        _notes = site.DesignNotes;
        _allowPageStyles = site.AllowPageLevelStyles;
        OnTokensChanged(_tokens);

        _css = site.DraftCss ?? string.Empty;
        _js = site.DraftJs ?? string.Empty;
        _stylesheets = site.ExternalStylesheetUrls?.ToList() ?? [];
        _scripts = site.ExternalScriptUrls?.ToList() ?? [];

        _headerId = site.HeaderPartialId;
        _footerId = site.FooterPartialId;

        _defaultCulture = site.DefaultCulture;
        _enabledCultures = new HashSet<string>(site.EnabledCultures.Select(c => c.Name), StringComparer.OrdinalIgnoreCase);

        _navigationMenuId = ResolveNavigationMenuId(site.NavigationMenuId);
        _notFoundId = site.NotFoundPageId;
        _errorId = site.ErrorPageId;
        _cookieConsent = site.CookieConsentEnabled;
        _corsOrigins = site.DeliveryCorsOrigins?.ToList() ?? [];
        _publicHosts = site.PublicHosts?.ToList() ?? [];
        _shareTtlHours = site.SharePreviewTtlHours > 0 ? site.SharePreviewTtlHours : CMSConsts.DefaultSharePreviewTtlHours;
    }

    protected void OnTokensChanged(string? value)
    {
        _tokens = value ?? string.Empty;
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(_tokens) ? "{}" : _tokens);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                _tokensError = L["CmsSite:TokensMustBeObject"];
                return;
            }

            var swatches = new List<TokenSwatch>();
            Collect(document.RootElement, string.Empty, swatches);
            _swatches = swatches;
            _tokensError = null;
        }
        catch (JsonException exception)
        {
            _tokensError = string.Format(L["CmsSite:TokensInvalid"], exception.Message);
        }

        static void Collect(JsonElement element, string group, List<TokenSwatch> swatches)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Object)
                {
                    Collect(property.Value, property.Name, swatches);
                }
                else if (property.Name.StartsWith("--", StringComparison.Ordinal))
                {
                    var value = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() ?? string.Empty : property.Value.GetRawText();
                    swatches.Add(new TokenSwatch(group, property.Name, value, SafeColor.IsMatch(value.Trim())));
                }
            }
        }
    }

    protected Task SaveDesignAsync() => RunAsync(async () =>
    {
        if (_tokensError != null)
        {
            await Message.WarnAsync(_tokensError);
            return;
        }

        Bind(await SiteSettingsAppService.UpdateDesignSystemAsync(new UpdateDesignSystemDto
        {
            DesignTokens = string.IsNullOrWhiteSpace(_tokens) ? "{}" : _tokens,
            DesignNotes = _notes,
            AllowPageLevelStyles = _allowPageStyles
        }));
        await Message.SuccessAsync(L["SavedSuccessfully"]);
    });

    protected void RestoreUnsavedCode()
    {
        if (_storedDraft == null)
        {
            return;
        }

        _css = _storedDraft.Css ?? string.Empty;
        _js = _storedDraft.Js ?? string.Empty;
        _offerRestore = false;
    }

    protected Task DiscardUnsavedCode() => ClearCodeDraftAsync();

    private string CodeDraftKey() =>
        Site == null ? string.Empty : SiteCodeSessionDraft.StorageKey(CurrentTenant.Id, Site.Id);

    private async Task TryReadCodeDraftAsync()
    {
        if (Site == null || string.IsNullOrEmpty(CodeDraftKey()))
        {
            return;
        }

        try
        {
            var raw = await JS.InvokeAsync<string?>("sessionStorage.getItem", CodeDraftKey());
            var draft = SiteCodeSessionDraft.TryParse(raw);
            if (!SiteCodeSessionDraft.ShouldOfferRestore(draft, Site.DraftCss, Site.DraftJs))
            {
                return;
            }

            _storedDraft = draft;
            _offerRestore = true;
            _lastWrittenDraft = raw;
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException)
        {
            Logger.LogDebug(ex, "Site code draft was not read from sessionStorage.");
        }
    }

    private async Task TryWriteCodeDraftAsync()
    {
        if (Site == null)
        {
            return;
        }

        var json = SiteCodeSessionDraft.Serialize(_css, _js);
        if (json == _lastWrittenDraft)
        {
            return;
        }

        try
        {
            await JS.InvokeVoidAsync("sessionStorage.setItem", CodeDraftKey(), json);
            _lastWrittenDraft = json;
            _storedDraft = SiteCodeSessionDraft.TryParse(json);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException)
        {
            Logger.LogDebug(ex, "Site code draft was not stored in sessionStorage.");
        }
    }

    private async Task ClearCodeDraftAsync()
    {
        _offerRestore = false;
        _storedDraft = null;
        _lastWrittenDraft = null;
        if (Site == null || string.IsNullOrEmpty(CodeDraftKey()))
        {
            return;
        }

        try
        {
            await JS.InvokeVoidAsync("sessionStorage.removeItem", CodeDraftKey());
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException)
        {
            Logger.LogDebug(ex, "Site code draft was not cleared from sessionStorage.");
        }
    }

    protected Task SaveCodeAsync() => RunAsync(async () =>
    {
        var saved = await _code.SaveAsync(
            () => _cssEditor?.ReadValueAsync() ?? Task.FromResult(_css),
            () => CanEditScripts
                ? _jsEditor?.ReadValueAsync() ?? Task.FromResult(_js)
                : Task.FromResult(Site?.DraftJs ?? _js),
            async (css, js) =>
            {
                _css = css;
                if (CanEditScripts)
                {
                    _js = js;
                }

                Bind(await SiteSettingsAppService.UpdateAssetsAsync(new UpdateSiteAssetsDto
                {
                    Css = css,
                    Js = CanEditScripts ? js : Site?.DraftJs,
                    ExternalStylesheetUrls = _stylesheets,
                    ExternalScriptUrls = CanEditScripts ? _scripts : Site?.ExternalScriptUrls ?? []
                }));
            });

        if (!saved)
        {
            await Message.ErrorAsync(L[CmsSiteCodeSession.ReadFailedKey]);
            return;
        }

        if (_cssEditor != null)
        {
            await _cssEditor.MarkSavedAsync();
        }

        if (_jsEditor != null)
        {
            await _jsEditor.MarkSavedAsync();
        }

        _cssDirty = false;
        _jsDirty = false;
        await ClearCodeDraftAsync();
        await Message.SuccessAsync(L["CmsSite:CodeSaved"]);
    });

    protected bool CanDiscardCode =>
        CanEditDesign
        && Site != null
        && (Site.HasUnpublishedAssets || HasUnsavedCode);

    protected Task DiscardCodeAsync() => RunAsync(async () =>
    {
        var discarded = await _code.DiscardAsync(
            () => Message.ConfirmAsync(L["CmsSite:DiscardConfirm"]),
            async () =>
            {
                Bind(await SiteSettingsAppService.DiscardAssetsDraftAsync());
                return (_css, _js);
            });
        if (!discarded)
        {
            return;
        }

        if (_cssEditor != null)
        {
            await _cssEditor.SetValueAsync(_css);
            await _cssEditor.MarkSavedAsync();
        }

        if (_jsEditor != null)
        {
            await _jsEditor.SetValueAsync(_js);
            await _jsEditor.MarkSavedAsync();
        }

        _cssDirty = false;
        _jsDirty = false;
        await ClearCodeDraftAsync();
        await Message.SuccessAsync(L["CmsSite:DraftDiscarded"]);
    });

    protected async Task PublishCodeAsync()
    {
        if (HasUnsavedCode)
        {
            await Message.WarnAsync(L["CmsSite:SaveBeforePublish"]);
            return;
        }

        if (!await Message.ConfirmAsync(L["CmsSite:PublishConfirm"]))
        {
            return;
        }

        await RunAsync(async () =>
        {
            Bind(await SiteSettingsAppService.PublishAssetsAsync());
            await Message.SuccessAsync(L["CmsSite:Published"]);
        });
    }

    protected Task SaveLayoutAsync() => RunAsync(async () =>
    {
        Bind(await SiteSettingsAppService.UpdateLayoutAsync(new UpdateSiteLayoutDto
        {
            HeaderPartialId = _headerId,
            FooterPartialId = _footerId,
            NavigationMenuId = Site?.NavigationMenuId
        }));
        await Message.SuccessAsync(L["SavedSuccessfully"]);
    });

    protected void ToggleCulture(string culture, bool enabled)
    {
        if (enabled)
        {
            _enabledCultures.Add(culture);
        }
        else if (!string.Equals(culture, _defaultCulture, StringComparison.OrdinalIgnoreCase))
        {
            _enabledCultures.Remove(culture);
        }
    }

    protected void OnDefaultCultureChanged(string? culture)
    {
        _defaultCulture = culture ?? string.Empty;
        if (!string.IsNullOrEmpty(_defaultCulture))
        {
            _enabledCultures.Add(_defaultCulture);
        }
    }

    protected Task SaveCulturesAsync() => RunAsync(async () =>
    {
        Bind(await SiteSettingsAppService.UpdateCulturesAsync(new UpdateSiteCulturesDto
        {
            DefaultCulture = _defaultCulture,
            EnabledCultures = _enabledCultures.ToList()
        }));
        BindBlogIndex(await BlogIndexAppService.GetAsync());
        await Message.SuccessAsync(L["SavedSuccessfully"]);
    });

    protected Task SaveBlogIndexAsync() => RunAsync(async () =>
    {
        BindBlogIndex(await BlogIndexAppService.UpdateAsync(new UpdateBlogIndexDto
        {
            Cultures = _blogIndex.Select(row => new BlogIndexCultureDto
            {
                Culture = row.Culture,
                Title = row.Title,
                Description = row.Description
            }).ToList()
        }));
        await Message.SuccessAsync(L["SavedSuccessfully"]);
    });

    private void BindBlogIndex(IReadOnlyList<BlogIndexCultureDto> items)
    {
        _blogIndex = items.Select(item =>
        {
            var known = AvailableCultures.FirstOrDefault(culture =>
                string.Equals(culture.Name, item.Culture, StringComparison.OrdinalIgnoreCase));
            return new BlogIndexEditorRow
            {
                Culture = item.Culture,
                DisplayName = known == null ? item.Culture : $"{known.DisplayName} ({item.Culture})",
                Title = item.Title,
                Description = item.Description,
                IsRightToLeft = known?.IsRightToLeft == true || item.Culture is "fa" or "ar"
            };
        }).ToList();
    }

    private sealed class BlogIndexEditorRow
    {
        public string Culture { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsRightToLeft { get; set; }
    }

    private List<BlogIndexEditorRow> _blogIndex = [];

    protected Task ExportAsync() => RunAsync(async () =>
    {
        var package = await TransferAppService.ExportAsync();
        await using var stream = package.GetStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        var fileName = string.IsNullOrWhiteSpace(package.FileName) ? "site.zip" : package.FileName;
        await JS.InvokeVoidAsync(
            "eval",
            "(()=>{const a=document.createElement('a');a.href='data:application/zip;base64," +
            Convert.ToBase64String(buffer.ToArray()) +
            "';a.download=" + System.Text.Json.JsonSerializer.Serialize(fileName) + ";a.click();})()");
    });

    protected Task ImportAsync(InputFileChangeEventArgs args) => RunAsync(async () =>
    {
        var file = args.File;
        await using var stream = file.OpenReadStream(200L * 1024 * 1024);
        var result = await TransferAppService.ImportAsync(new RemoteStreamContent(stream, file.Name, file.ContentType ?? "application/zip"));
        await Message.SuccessAsync(string.Format(L["Transfer:Imported"], result.PagesCreated, result.PagesSkipped, result.MediaImported));
        foreach (var warning in result.Warnings.Take(5))
        {
            await Message.WarnAsync(warning);
        }

        await LoadAsync();
    });

    protected Task SaveGeneralAsync() => RunAsync(async () =>
    {
        Bind(await SiteSettingsAppService.UpdateGeneralAsync(new UpdateSiteGeneralDto
        {
            NavigationMenuId = _navigationMenuId,
            NotFoundPageId = _notFoundId,
            ErrorPageId = _errorId,
            CookieConsentEnabled = _cookieConsent,
            DeliveryCorsOrigins = _corsOrigins,
            PublicHosts = _publicHosts,
            SharePreviewTtlHours = Math.Clamp(_shareTtlHours, 1, 720)
        }));
        await Message.SuccessAsync(L["SavedSuccessfully"]);
    });

    protected Task OnRevisionRestoredAsync() => LoadAsync();

    protected Task AskDesignSystemAsync() =>
        _assistant?.AskAsync(CmsHooshvareShortcuts.For(SufiCMSHooshvareKeys.SiteBuilder, L,
            SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.ProposeDesignSystem).FirstOrDefault() ?? string.Empty) ?? Task.CompletedTask;

    protected IDictionary<string, string> BuildAssistantContext() => new Dictionary<string, string>
    {
        [SufiCMSHooshvareKeys.Context.Operation] = ActiveTab ?? "design"
    };

    protected async Task OnAssistantActionResolvedAsync(CmsPendingActionDto action)
    {
        await LoadAsync();
        StateHasChanged();
    }

    protected void OpenCreateWebhook()
    {
        _webhookEditId = null;
        _webhookInput = new CreateUpdateCmsWebhookDto { Events = WebhookEvents.ToList() };
        _webhookOpen = true;
    }

    protected void OpenEditWebhook(CmsWebhookSubscriptionDto webhook)
    {
        _webhookEditId = webhook.Id;
        _webhookInput = new CreateUpdateCmsWebhookDto
        {
            Name = webhook.Name,
            Url = webhook.Url,
            Events = webhook.Events.ToList(),
            IsActive = webhook.IsActive
        };
        _webhookOpen = true;
    }

    protected void ToggleWebhookEvent(string eventName, bool enabled)
    {
        _webhookInput.Events.Remove(eventName);
        if (enabled)
        {
            _webhookInput.Events.Add(eventName);
        }
    }

    protected Task SaveWebhookAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(_webhookInput.Name) || !Uri.TryCreate(_webhookInput.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            await Message.WarnAsync(L["CmsWebhooks:InvalidInput"]);
            return;
        }

        if (_webhookEditId is { } id)
        {
            await WebhookAppService.UpdateAsync(id, _webhookInput);
            await Message.SuccessAsync(L["SavedSuccessfully"]);
        }
        else
        {
            ShowSecret((await WebhookAppService.CreateAsync(_webhookInput)).Secret);
        }

        _webhookOpen = false;
        Webhooks = await WebhookAppService.GetListAsync();
    });

    protected async Task RotateSecretAsync(CmsWebhookSubscriptionDto webhook)
    {
        if (await Message.ConfirmAsync(string.Format(L["CmsWebhooks:RotateConfirm"], webhook.Name)))
        {
            await RunAsync(async () => ShowSecret((await WebhookAppService.RotateSecretAsync(webhook.Id)).Secret));
        }
    }

    protected async Task DeleteWebhookAsync(CmsWebhookSubscriptionDto webhook)
    {
        if (!await Message.ConfirmAsync(string.Format(L["CmsWebhooks:DeleteConfirm"], webhook.Name)))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await WebhookAppService.DeleteAsync(webhook.Id);
            Webhooks = await WebhookAppService.GetListAsync();
            await Message.SuccessAsync(L["DeletedSuccessfully"]);
        });
    }

    protected Task SendTestAsync(CmsWebhookSubscriptionDto webhook) => RunAsync(async () =>
    {
        await WebhookAppService.SendTestAsync(webhook.Id);
        await Message.InfoAsync(L["CmsWebhooks:TestQueued"]);
    });

    protected Task OpenDeliveriesAsync(CmsWebhookSubscriptionDto webhook) => RunAsync(async () =>
    {
        _deliveriesFor = webhook;
        _deliveries = await WebhookAppService.GetDeliveriesAsync(webhook.Id);
        _deliveriesOpen = true;
    });

    protected async Task CopySecretAsync()
    {
        if (!string.IsNullOrEmpty(_webhookSecret))
        {
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", _webhookSecret);
            await Message.SuccessAsync(L["CmsWebhooks:SecretCopied"]);
        }
    }

    protected void CloseSecret(bool open)
    {
        _secretOpen = open;
        if (!open)
        {
            _webhookSecret = null;
        }
    }

    private void ShowSecret(string secret)
    {
        _webhookSecret = secret;
        _secretOpen = true;
    }

    protected string PageTitle(Guid? id, IEnumerable<PageListItemDto> pages) =>
        id is { } value ? pages.FirstOrDefault(p => p.Id == value)?.Title ?? value.ToString("D") : L["CmsSite:None"];

    protected static int Percent(long used, int max) => max <= 0 ? 0 : (int)Math.Clamp(used * 100 / max, 0, 100);

    private async Task RunAsync(Func<Task> action)
    {
        _busy = true;
        try
        {
            await action();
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

    private static string PrettyJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return "{}";
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
