using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Features;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Pages.Admin;

public partial class LiveChatInboxEditorPage
{
    public const string SettingsTabId = "livechat-inboxes";

    private const int EmbedTabIndex = 4;

    private static class LoadingKeys
    {
        public const string Load = "load-inbox";
        public const string Save = "save-inbox";
    }

    public static string CreateRoute(Guid projectId) =>
        $"/panel/admin/works/projects/{projectId}/livechat/inboxes/new";

    public static string EditRoute(Guid projectId, Guid inboxId) =>
        $"/panel/admin/works/projects/{projectId}/livechat/inboxes/{inboxId}";

    public static string SettingsRoute(Guid projectId) =>
        $"/panel/admin/works/projects/{projectId}/settings?section={SettingsTabId}";

    [Parameter] public Guid ProjectId { get; set; }

    [Parameter] public Guid InboxId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    [Inject] protected IFeatureChecker Features { get; set; } = default!;

    private ILiveChatInboxAppService InboxAppService => LazyGetRequiredService(ref _inboxAppService);
    private ILiveChatInboxAppService? _inboxAppService;
    private IHelpDeskProjectAiWorkspaceAssignmentAppService AssignmentAppService => LazyGetRequiredService(ref _assignmentAppService);
    private IHelpDeskProjectAiWorkspaceAssignmentAppService? _assignmentAppService;
    private IHooshvareDefinitionAppService HooshvareDefinitionAppService => LazyGetRequiredService(ref _hooshvareDefinitionAppService);
    private IHooshvareDefinitionAppService? _hooshvareDefinitionAppService;

    private bool _interactiveIntake;
    private bool _loading = true;
    private bool _formReady;
    private bool _loadInFlight;
    private bool _reloadRequested;
    private bool _hasLoaded;
    private string? _appliedTitle;
    private string? _appliedSubtitle;
    private bool _selectEmbedAfterLoad;
    private Guid _loadedProjectId;
    private Guid _loadedInboxId;
    private int _editorTabIndex;
    private UpdateLiveChatInboxInput _edit = new();
    private List<string> _originTags = new();
    private string _originsText = string.Empty;
    private string _maxAiRepliesText = string.Empty;
    private string _maxAiTokensText = string.Empty;
    private string _maxAttachmentBytesText = string.Empty;
    private string _embedToken = string.Empty;
    private string _publicPageUrl = string.Empty;
    private string _scriptSnippet = string.Empty;
    private Guid? _selectedHooshvareId;
    private bool _useProjectAiFallback = true;
    private HelpDeskProjectAiWorkspaceAssignmentDto? _projectFallbackAssignment;
    private string? _effectiveHooshvareName;
    private string? _effectiveWorkspaceName;
    private bool _requireOperatorForAnonymous = true;
    private IReadOnlyList<LiveChatPublishedIntakeFormDto> _publishedIntakeForms = [];
    private bool _inheritAllowComposerEmoji = true;
    private bool _inheritAllowComposerAudio;
    private bool _inheritAllowComposerAttachment;
    private bool _inheritAllowComposerModelSelector;
    private bool _inheritAllowComposerContext;

    private bool IsCreate => InboxId == Guid.Empty;

    private (LiveChatAiReachability State, string? Reason) CurrentReachability =>
        LiveChatAiReachabilityRules.Evaluate(
            _edit.AiEnabled,
            _edit.InitialHandoffMode,
            _edit.AllowOperatorToAiHandoff,
            _edit.AllowAnonymous,
            _requireOperatorForAnonymous,
            !string.IsNullOrWhiteSpace(_effectiveWorkspaceName));

    private static readonly string[] LanguageDelimiters = ["Enter", "NumpadEnter", "Tab", ",", "Comma", " "];

    private List<string> LanguageTags
    {
        get => _edit.OfferedLanguages;
        set => _edit.OfferedLanguages = value ?? new List<string>();
    }

    private string IntakeFormIdText => _edit.IntakeFormDefinitionId?.ToString("D") ?? string.Empty;

    private IEnumerable<LiveChatPublishedIntakeFormDto> IntakeFormChoices
    {
        get
        {
            var choices = _publishedIntakeForms.ToList();
            if (_edit.IntakeFormDefinitionId is Guid current && choices.All(form => form.Id != current))
            {
                choices.Insert(0, new LiveChatPublishedIntakeFormDto
                {
                    Id = current,
                    Title = $"{L["LiveChat:IntakeFormMissing"].Value} ({current:D})"
                });
            }

            return choices;
        }
    }

    private void OnIntakeFormChanged(string? value)
    {
        _edit.IntakeFormDefinitionId = Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }

    private List<string> OriginTags
    {
        get => _originTags;
        set
        {
            _originTags = value ?? new List<string>();
            _originsText = string.Join('\n', _originTags);
        }
    }

    private int MaxAiRepliesValue
    {
        get => int.TryParse(_maxAiRepliesText, out var value) ? value : 0;
        set => SetOptionalNumber(ref _maxAiRepliesText, value);
    }

    private int MaxAiTokensValue
    {
        get => int.TryParse(_maxAiTokensText, out var value) ? value : 0;
        set => SetOptionalNumber(ref _maxAiTokensText, value);
    }

    private long MaxAttachmentBytesValue
    {
        get => long.TryParse(_maxAttachmentBytesText, out var value) ? value : 0;
        set => SetOptionalNumber(ref _maxAttachmentBytesText, value);
    }

    private int WidgetOffsetX
    {
        get => EnsureWidgetOptions().OffsetX;
        set => EnsureWidgetOptions().OffsetX = ClampNonNegative(value);
    }

    private int WidgetOffsetY
    {
        get => EnsureWidgetOptions().OffsetY;
        set => EnsureWidgetOptions().OffsetY = ClampNonNegative(value);
    }

    private int WidgetZIndex
    {
        get => EnsureWidgetOptions().ZIndex;
        set => EnsureWidgetOptions().ZIndex = ClampNonNegative(value);
    }

    private int WidgetLauncherSize
    {
        get => EnsureWidgetOptions().LauncherSizePx;
        set => EnsureWidgetOptions().LauncherSizePx = ClampNonNegative(value);
    }

    private int WidgetPanelWidth
    {
        get => EnsureWidgetOptions().PanelWidthPx;
        set => EnsureWidgetOptions().PanelWidthPx = ClampNonNegative(value);
    }

    private int WidgetPanelHeight
    {
        get => EnsureWidgetOptions().PanelHeightPx;
        set => EnsureWidgetOptions().PanelHeightPx = ClampNonNegative(value);
    }

    private int WidgetPanelRadius
    {
        get => EnsureWidgetOptions().PanelBorderRadiusPx;
        set => EnsureWidgetOptions().PanelBorderRadiusPx = ClampNonNegative(value);
    }

    private string LauncherIconUrl
    {
        get => EnsureWidgetOptions().LauncherIconUrl ?? string.Empty;
        set => EnsureWidgetOptions().LauncherIconUrl = value ?? string.Empty;
    }

    private string CustomCss
    {
        get => EnsureWidgetOptions().CustomCss ?? string.Empty;
        set => EnsureWidgetOptions().CustomCss = value ?? string.Empty;
    }

    private bool EffectiveAllowComposerEmoji =>
        EnsureWidgetOptions().AllowComposerEmoji ?? _inheritAllowComposerEmoji;

    private bool EffectiveAllowComposerAudio =>
        EnsureWidgetOptions().AllowComposerAudio ?? _inheritAllowComposerAudio;

    private bool EffectiveAllowComposerAttachment =>
        EnsureWidgetOptions().AllowComposerAttachment ?? _inheritAllowComposerAttachment;

    private bool EffectiveAllowComposerModelSelector =>
        EnsureWidgetOptions().AllowComposerModelSelector ?? _inheritAllowComposerModelSelector;

    private bool EffectiveAllowComposerContext =>
        EnsureWidgetOptions().AllowComposerContext ?? _inheritAllowComposerContext;

    private bool HasComposerToolbarOverride
    {
        get
        {
            var options = _edit.WidgetOptions;
            return options != null &&
                   (options.AllowComposerEmoji.HasValue ||
                    options.AllowComposerAudio.HasValue ||
                    options.AllowComposerAttachment.HasValue ||
                    options.AllowComposerModelSelector.HasValue ||
                    options.AllowComposerContext.HasValue);
        }
    }

    private string ComposerToolsStatusText
    {
        get
        {
            var hooshvareId = ResolveInheritedHooshvareId();
            if (hooshvareId is null)
            {
                return L["LiveChat:ComposerToolsNoHooshvare"].Value;
            }

            return HasComposerToolbarOverride
                ? L["LiveChat:ComposerToolsOverridden"].Value
                : L["LiveChat:ComposerToolsInherited"].Value;
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        ApplyPageTitle();
        if (ProjectId == Guid.Empty)
        {
            return;
        }

        if (_loadInFlight)
        {
            _reloadRequested = true;
            return;
        }

        if (_hasLoaded && _loadedProjectId == ProjectId && _loadedInboxId == InboxId && _formReady)
        {
            return;
        }

        do
        {
            _reloadRequested = false;
            var projectId = ProjectId;
            var inboxId = InboxId;
            _loadInFlight = true;
            _loading = true;
            _formReady = false;
            try
            {
                if (inboxId == Guid.Empty)
                {
                    await InitializeCreateAsync();
                }
                else
                {
                    await LoadInboxAsync(inboxId);
                }

                if (projectId == ProjectId && inboxId == InboxId && _formReady)
                {
                    _loadedProjectId = projectId;
                    _loadedInboxId = inboxId;
                    _hasLoaded = true;
                    ApplyPageTitle();
                }
            }
            finally
            {
                _loadInFlight = false;
                _loading = false;
            }
        }
        while (_reloadRequested || (_formReady && (_loadedProjectId != ProjectId || _loadedInboxId != InboxId)));
    }

    private void ApplyPageTitle()
    {
        var title = IsCreate ? L["LiveChat:CreateInbox"].Value : L["LiveChat:EditInbox"].Value;
        if (!string.Equals(_appliedTitle, title, StringComparison.Ordinal))
        {
            _appliedTitle = title;
            PageLayout.Title = title;
        }

        var subtitle = IsCreate || string.IsNullOrWhiteSpace(_edit.Name)
            ? L["LiveChat:InboxDialogHint"].Value
            : _edit.Name;
        if (string.Equals(_appliedSubtitle, subtitle, StringComparison.Ordinal))
        {
            return;
        }

        _appliedSubtitle = subtitle;
        PageLayout.Subtitle = subtitle;
    }

    private async Task InitializeCreateAsync()
    {
        _edit = new UpdateLiveChatInboxInput
        {
            IsActive = true,
            AiEnabled = true,
            RequireContactBeforeChat = true,
            AllowAnonymous = true,
            WidgetOptions = LiveChatWidgetOptions.CreateDefault()
        };
        OriginTags = new List<string>();
        _maxAiRepliesText = string.Empty;
        _maxAiTokensText = string.Empty;
        _maxAttachmentBytesText = string.Empty;
        _embedToken = string.Empty;
        _publicPageUrl = string.Empty;
        _scriptSnippet = string.Empty;
        _selectedHooshvareId = null;
        _useProjectAiFallback = true;
        _effectiveHooshvareName = null;
        _effectiveWorkspaceName = null;
        _editorTabIndex = 0;
        await LoadAiPreviewAsync();
        await LoadInteractiveIntakeAsync();
        _formReady = true;
    }

    private async Task LoadInboxAsync(Guid inboxId)
    {
        LiveChatInboxConfigDto? inbox = null;
        var loaded = false;
        await ExecuteWithLoadingAsync(async () =>
        {
            inbox = await InboxAppService.GetAsync(inboxId);
            loaded = true;
        }, LoadingKeys.Load);

        if (!loaded || inbox == null)
        {
            return;
        }

        if (inbox.ProjectId != ProjectId)
        {
            Cancel();
            return;
        }

        ApplyInbox(inbox);
        await LoadInteractiveIntakeAsync();
        await LoadAiPreviewAsync();
        _editorTabIndex = _selectEmbedAfterLoad ? EmbedTabIndex : 0;
        _selectEmbedAfterLoad = false;
        _formReady = true;
    }

    private void ApplyInbox(LiveChatInboxConfigDto inbox)
    {
        _edit = new UpdateLiveChatInboxInput
        {
            Name = inbox.Name,
            Slug = inbox.Slug,
            IsActive = inbox.IsActive,
            AllowAnonymous = inbox.AllowAnonymous,
            RequireContactBeforeChat = inbox.RequireContactBeforeChat,
            AiEnabled = inbox.AiEnabled,
            DefaultAiHooshvareId = inbox.DefaultAiHooshvareId,
            InitialHandoffMode = inbox.InitialHandoffMode,
            AllowOperatorToAiHandoff = inbox.AllowOperatorToAiHandoff,
            AllowAiToOperatorHandoff = inbox.AllowAiToOperatorHandoff,
            AllowCreateTicket = inbox.AllowCreateTicket,
            AutoCreateTicketOnClose = inbox.AutoCreateTicketOnClose,
            MaxAiRepliesPerSession = inbox.MaxAiRepliesPerSession,
            MaxAiTokensPerSession = inbox.MaxAiTokensPerSession,
            MaxAttachmentBytesPerSession = inbox.MaxAttachmentBytesPerSession,
            WidgetOptions = (inbox.WidgetOptions ?? LiveChatWidgetOptions.CreateDefault()).Clone(),
            IntakeFormDefinitionId = inbox.IntakeFormDefinitionId,
            LanguageStepEnabled = inbox.LanguageStepEnabled,
            OfferedLanguages = inbox.OfferedLanguages?.ToList() ?? new List<string>()
        };
        OriginTags = inbox.AllowedOrigins ?? new List<string>();
        _maxAiRepliesText = inbox.MaxAiRepliesPerSession?.ToString() ?? string.Empty;
        _maxAiTokensText = inbox.MaxAiTokensPerSession?.ToString() ?? string.Empty;
        _maxAttachmentBytesText = inbox.MaxAttachmentBytesPerSession?.ToString() ?? string.Empty;
        _selectedHooshvareId = inbox.DefaultAiHooshvareId;
        _useProjectAiFallback = inbox.UsesProjectAiFallback;
        _effectiveHooshvareName = inbox.EffectiveAiHooshvareName;
        _effectiveWorkspaceName = inbox.EffectiveAiWorkspaceName;
        _requireOperatorForAnonymous = inbox.RequireOperatorForAnonymousAi;
        UpdateEmbedDetails(inbox.EmbedToken, _edit.WidgetOptions);
    }

    private async Task LoadAiPreviewAsync()
    {
        try
        {
            await LoadProjectFallbackAssignmentAsync();
            ApplyEffectivePreviewFromFallback();
            await RefreshInheritedComposerToolbarAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(
                exception,
                "LiveChat inbox AI preview could not be loaded for project {ProjectId}.",
                ProjectId);
        }
    }

    private async Task LoadProjectFallbackAssignmentAsync()
    {
        if (!await ProjectSettingsSectionVisibility.AllowAsync(HelpDeskPermissions.Projects.ManageAIWorkspaces, IsGrantedAsync))
        {
            _projectFallbackAssignment = null;
            return;
        }

        var assignments = await AssignmentAppService.GetListAsync(ProjectId);
        _projectFallbackAssignment = assignments.FirstOrDefault(x => x.Purpose == HelpDeskAiWorkspacePurpose.LiveChat)
            ?? assignments.FirstOrDefault(x => x.Purpose == HelpDeskAiWorkspacePurpose.Default);
    }

    private async Task OnUseProjectFallbackChangedAsync(bool value)
    {
        _useProjectAiFallback = value;
        if (value)
        {
            _selectedHooshvareId = null;
            _edit.DefaultAiHooshvareId = null;
            ApplyEffectivePreviewFromFallback();
        }

        await RefreshInheritedComposerToolbarAsync();
    }

    private Task OnPrimaryColorChangedAsync(string? value)
    {
        EnsureWidgetOptions().PrimaryColor = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private Task OnTextColorChangedAsync(string? value)
    {
        EnsureWidgetOptions().TextColor = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private LiveChatWidgetOptions EnsureWidgetOptions()
    {
        _edit.WidgetOptions ??= LiveChatWidgetOptions.CreateDefault();
        return _edit.WidgetOptions;
    }

    private Task OnAllowComposerEmojiChanged(bool value)
    {
        EnsureWidgetOptions().AllowComposerEmoji = value;
        return Task.CompletedTask;
    }

    private Task OnAllowComposerAudioChanged(bool value)
    {
        EnsureWidgetOptions().AllowComposerAudio = value;
        return Task.CompletedTask;
    }

    private Task OnAllowComposerAttachmentChanged(bool value)
    {
        EnsureWidgetOptions().AllowComposerAttachment = value;
        return Task.CompletedTask;
    }

    private Task OnAllowComposerModelSelectorChanged(bool value)
    {
        EnsureWidgetOptions().AllowComposerModelSelector = value;
        return Task.CompletedTask;
    }

    private Task OnAllowComposerContextChanged(bool value)
    {
        EnsureWidgetOptions().AllowComposerContext = value;
        return Task.CompletedTask;
    }

    private void ResetComposerToolbarToHooshvare()
    {
        var options = EnsureWidgetOptions();
        options.AllowComposerEmoji = null;
        options.AllowComposerAudio = null;
        options.AllowComposerAttachment = null;
        options.AllowComposerModelSelector = null;
        options.AllowComposerContext = null;
    }

    private Guid? ResolveInheritedHooshvareId()
    {
        if (_useProjectAiFallback)
        {
            var fallbackId = _projectFallbackAssignment?.HooshvareId;
            return fallbackId is Guid id && id != Guid.Empty ? id : null;
        }

        return _selectedHooshvareId is Guid selected && selected != Guid.Empty ? selected : null;
    }

    private async Task RefreshInheritedComposerToolbarAsync()
    {
        var hooshvareId = ResolveInheritedHooshvareId();
        if (hooshvareId is not Guid id)
        {
            ApplyInheritedComposerToolbarDefaults();
            return;
        }

        try
        {
            var hooshvare = await HooshvareDefinitionAppService.GetAsync(id);
            ApplyInheritedComposerToolbar(
                hooshvare.RuntimeOptions?.AllowComposerEmoji ?? true,
                hooshvare.RuntimeOptions?.AllowComposerAudio ?? false,
                hooshvare.RuntimeOptions?.AllowComposerAttachment ?? false,
                hooshvare.AllowUserModelSelection,
                hooshvare.RuntimeOptions?.AllowComposerContext ?? false);
        }
        catch
        {
            ApplyInheritedComposerToolbarDefaults();
        }
    }

    private void ApplyInheritedComposerToolbar(
        bool allowEmoji,
        bool allowAudio,
        bool allowAttachment,
        bool allowModelSelector,
        bool allowContext)
    {
        _inheritAllowComposerEmoji = allowEmoji;
        _inheritAllowComposerAudio = allowAudio;
        _inheritAllowComposerAttachment = allowAttachment;
        _inheritAllowComposerModelSelector = allowModelSelector;
        _inheritAllowComposerContext = allowContext;
    }

    private void ApplyInheritedComposerToolbarDefaults()
    {
        ApplyInheritedComposerToolbar(
            allowEmoji: true,
            allowAudio: false,
            allowAttachment: false,
            allowModelSelector: false,
            allowContext: false);
    }

    private async Task OnHooshvareChangedAsync(Guid? hooshvareId)
    {
        _selectedHooshvareId = hooshvareId;
        _useProjectAiFallback = !hooshvareId.HasValue;
        _edit.DefaultAiHooshvareId = hooshvareId;
        if (!hooshvareId.HasValue)
        {
            ApplyEffectivePreviewFromFallback();
            await RefreshInheritedComposerToolbarAsync();
        }
    }

    private Task OnHooshvareDetailsChangedAsync(HooshvareDefinitionListDto? hooshvare)
    {
        _effectiveHooshvareName = hooshvare?.DisplayName;
        _effectiveWorkspaceName = hooshvare?.WorkspaceName;
        if (hooshvare != null)
        {
            ApplyInheritedComposerToolbar(
                hooshvare.AllowComposerEmoji,
                hooshvare.AllowComposerAudio,
                hooshvare.AllowComposerAttachment,
                hooshvare.AllowUserModelSelection,
                hooshvare.AllowComposerContext);
        }

        return Task.CompletedTask;
    }

    private void ApplyEffectivePreviewFromFallback()
    {
        if (_projectFallbackAssignment == null)
        {
            return;
        }

        _effectiveHooshvareName = _projectFallbackAssignment.HooshvareName;
        _effectiveWorkspaceName = _projectFallbackAssignment.WorkspaceName;
    }

    private void UpdateEmbedDetails(string embedToken, LiveChatWidgetOptions? options = null)
    {
        _embedToken = embedToken;
        var baseUrl = NavigationManager.BaseUri.TrimEnd('/');
        _publicPageUrl = LiveChatEmbedSnippet.BuildPublicPageUrl(baseUrl, embedToken);
        _scriptSnippet = LiveChatEmbedSnippet.BuildScriptSnippet(
            baseUrl,
            embedToken,
            options ?? _edit.WidgetOptions ?? LiveChatWidgetOptions.CreateDefault());
    }

    private string? _autoSlug;

    private static readonly string[] OriginDelimiters = ["Enter", "NumpadEnter", "Tab", ",", "Comma", " "];

    private void SyncSlugFromName()
    {
        if (!IsCreate)
        {
            return;
        }

        var previousAuto = _autoSlug;
        var nextAuto = LiveChatInboxSlug.TryFromName(_edit.Name);
        if (string.IsNullOrWhiteSpace(_edit.Slug) || string.Equals(_edit.Slug, previousAuto, StringComparison.Ordinal))
        {
            _edit.Slug = nextAuto ?? string.Empty;
            _autoSlug = nextAuto;
        }
    }

    private async Task LoadInteractiveIntakeAsync()
    {
        _interactiveIntake = await Features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatInteractiveIntake);
        try
        {
            var published = await InboxAppService.GetPublishedIntakeFormsAsync();
            _publishedIntakeForms = published.Items;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "LiveChat inbox editor could not load published intake forms.");
            _publishedIntakeForms = [];
        }
    }

    private async Task SaveAsync()
    {
        if (LiveChatInboxEditorIntake.BlockSaveForMissingLanguages(
                _interactiveIntake,
                _edit.LanguageStepEnabled,
                _edit.OfferedLanguages?.Count ?? 0))
        {
            await Message.WarnAsync(L[LiveChatInboxEditorIntake.LanguagesRequiredKey]);
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _originsText = string.Join('\n', _originTags);
            _edit.AllowedOrigins = (_originsText ?? string.Empty)
                .Split(['\n', '\r', ' ', ',', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            _edit.MaxAiRepliesPerSession = int.TryParse(_maxAiRepliesText, out var maxReplies) ? maxReplies : null;
            _edit.MaxAiTokensPerSession = int.TryParse(_maxAiTokensText, out var maxTokens) ? maxTokens : null;
            _edit.MaxAttachmentBytesPerSession = long.TryParse(_maxAttachmentBytesText, out var maxBytes) ? maxBytes : null;
            _edit.DefaultAiHooshvareId = _useProjectAiFallback ? null : _selectedHooshvareId;
            if (!_edit.AiEnabled)
            {
                if (_edit.InitialHandoffMode == LiveChatInitialHandoffMode.StartWithAi)
                {
                    _edit.InitialHandoffMode = LiveChatInitialHandoffMode.StartWithQueue;
                }

                _edit.AllowOperatorToAiHandoff = false;
            }

            if (IsCreate)
            {
                var created = await InboxAppService.CreateAsync(new CreateLiveChatInboxInput
                {
                    ProjectId = ProjectId,
                    Name = _edit.Name,
                    Slug = _edit.Slug,
                    IsActive = _edit.IsActive,
                    AllowAnonymous = _edit.AllowAnonymous,
                    RequireContactBeforeChat = _edit.RequireContactBeforeChat,
                    AiEnabled = _edit.AiEnabled,
                    DefaultAiHooshvareId = _edit.DefaultAiHooshvareId,
                    AllowedOrigins = _edit.AllowedOrigins,
                    InitialHandoffMode = _edit.InitialHandoffMode,
                    AllowOperatorToAiHandoff = _edit.AllowOperatorToAiHandoff,
                    AllowAiToOperatorHandoff = _edit.AllowAiToOperatorHandoff,
                    AllowCreateTicket = _edit.AllowCreateTicket,
                    AutoCreateTicketOnClose = _edit.AutoCreateTicketOnClose,
                    MaxAiRepliesPerSession = _edit.MaxAiRepliesPerSession,
                    MaxAiTokensPerSession = _edit.MaxAiTokensPerSession,
                    MaxAttachmentBytesPerSession = _edit.MaxAttachmentBytesPerSession,
                    WidgetOptions = _edit.WidgetOptions,
                    IntakeFormDefinitionId = _edit.IntakeFormDefinitionId,
                    LanguageStepEnabled = _edit.LanguageStepEnabled,
                    OfferedLanguages = _edit.OfferedLanguages
                });
                _edit.WidgetOptions = (created.WidgetOptions ?? LiveChatWidgetOptions.CreateDefault()).Clone();
                UpdateEmbedDetails(created.EmbedToken, created.WidgetOptions);
                _effectiveHooshvareName = created.EffectiveAiHooshvareName;
                _effectiveWorkspaceName = created.EffectiveAiWorkspaceName;
                _selectEmbedAfterLoad = true;
                await Message.SuccessAsync(L["SavedSuccessfully"]);
                NavigationManager.NavigateTo(
                    EditRoute(ProjectId, created.Id),
                    new NavigationOptions { ReplaceHistoryEntry = true });
            }
            else
            {
                var updated = await InboxAppService.UpdateAsync(InboxId, _edit);
                _edit.WidgetOptions = (updated.WidgetOptions ?? LiveChatWidgetOptions.CreateDefault()).Clone();
                UpdateEmbedDetails(updated.EmbedToken, updated.WidgetOptions);
                _effectiveHooshvareName = updated.EffectiveAiHooshvareName;
                _effectiveWorkspaceName = updated.EffectiveAiWorkspaceName;
                ApplyPageTitle();
                await Message.SuccessAsync(L["SavedSuccessfully"]);
            }
        }, LoadingKeys.Save);
    }

    private void Cancel()
    {
        NavigationManager.NavigateTo(SettingsRoute(ProjectId));
    }

    private async Task CopyAsync(string text)
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
            await Message.SuccessAsync(L["CopiedToClipboard"]);
        }
        catch
        {
            await Message.ErrorAsync(L["UnableToCopyToClipboard"]);
        }
    }

    private static void SetOptionalNumber(ref string text, int value)
    {
        var normalized = value < 0 ? 0 : value;
        if (string.IsNullOrWhiteSpace(text) && normalized == 0)
        {
            return;
        }

        text = normalized.ToString();
    }

    private static void SetOptionalNumber(ref string text, long value)
    {
        var normalized = value < 0 ? 0 : value;
        if (string.IsNullOrWhiteSpace(text) && normalized == 0)
        {
            return;
        }

        text = normalized.ToString();
    }

    private static int ClampNonNegative(int value) => value < 0 ? 0 : value;
}
