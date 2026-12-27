using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Tags;
using SufiChain.SufiPlatform.Tags.Tags;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Actions;
using SufiChain.SufiBlazor.Components.Feedback;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Toolbars;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiCom;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Features;
using Volo.Abp;
using Volo.Abp.Features;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;

public partial class ArticleEditor : KnowledgeBaseComponentBase, IDisposable, IAsyncDisposable
{
    [Inject]
    protected IFeatureChecker FeatureChecker { get; set; } = default!;

    private Guid? _aiSessionArticleId;
    protected static class LoadingKeys
    {
        public const string LoadProjects = "load-projects";
        public const string LoadArticle = "load-article";
        public const string SaveDraft = "save-draft";
        public const string Publish = "publish";
        public const string Ai = "ai";
        public const string Rag = "rag";
        public const string RagSmoke = "rag-smoke";
        public const string Voice = "voice";
        public const string Storage = "storage";
    }

    private enum EditorTool
    {
        None,
        Ai,
        Media,
        Versions,
        Rag
    }

    [Parameter] public Guid? ArticleId { get; set; }
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IKnowledgeBasePublicUrlResolver PublicUrls { get; set; } = default!;

    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;

    private IKBProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IKBProjectAppService? _projectAppService;

    private IKBPublicCategoryAppService CategoryAppService => LazyGetRequiredService(ref _categoryAppService);
    private IKBPublicCategoryAppService? _categoryAppService;

    private IKBArticleVersionAppService VersionAppService => LazyGetRequiredService(ref _versionAppService);
    private IKBArticleVersionAppService? _versionAppService;

    private IKBArticleIndexingStatusAppService IndexingStatusAppService => LazyGetRequiredService(ref _indexingStatusAppService);
    private IKBArticleIndexingStatusAppService? _indexingStatusAppService;

    private IKBEditorAiModeratorAppService EditorAiAppService => LazyGetRequiredService(ref _editorAiAppService);
    private IKBEditorAiModeratorAppService? _editorAiAppService;

    private IKBRagSmokeTestAppService RagSmokeTestAppService => LazyGetRequiredService(ref _ragSmokeTestAppService);
    private IKBRagSmokeTestAppService? _ragSmokeTestAppService;

    private IKBStorageAdminAppService StorageAdminAppService => LazyGetRequiredService(ref _storageAdminAppService);
    private IKBStorageAdminAppService? _storageAdminAppService;

    private IKBArticleTagAppService ArticleTagAppService => LazyGetRequiredService(ref _articleTagAppService);
    private IKBArticleTagAppService? _articleTagAppService;

    private IChatSessionAppService ChatSessionAppService => LazyGetRequiredService(ref _chatSessionAppService);
    private IChatSessionAppService? _chatSessionAppService;

    private IChatComposerCapabilitiesAppService ComposerCapabilitiesAppService => LazyGetRequiredService(ref _composerCapabilitiesAppService);
    private IChatComposerCapabilitiesAppService? _composerCapabilitiesAppService;

    private IHooshvareCatalogAppService HooshvareCatalogAppService => LazyGetRequiredService(ref _hooshvareCatalogAppService);
    private IHooshvareCatalogAppService? _hooshvareCatalogAppService;

    [Inject] protected ArticleEditorToolbarActionService ToolbarActionService { get; set; } = default!;

    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    [Inject] protected IChatHubClientService HubClientService { get; set; } = default!;

    private IReadOnlyList<KBProjectListDto> _projects = Array.Empty<KBProjectListDto>();
    private IReadOnlyList<MenuItemTreeDto> _categories = Array.Empty<MenuItemTreeDto>();
    private KBArticleDetailDto? _article;
    private IReadOnlyList<KBArticleVersionListDto> _versions = Array.Empty<KBArticleVersionListDto>();
    private KBArticleVersionListDto? _selectedVersion;
    private string _selectedVersionContent = string.Empty;
    private EditorTool _activeTool = EditorTool.None;
    private int _editorRenderKey;
    private SbRichTextEditor? _articleEditor;
    private string _title = string.Empty;
    private string? _slug;
    private string _content = string.Empty;
    private string _loadedContent = string.Empty;
    private string _languageCode = string.Empty;
    private string _projectIdText = string.Empty;
    private string _categoryIdText = string.Empty;
    private string _visibility = ArticleVisibility.Public.ToString();
    private bool _importDialogOpen;
    private List<TagDto> _articleTags = new();
    private List<TagDto> _loadedArticleTags = new();
#pragma warning disable CS0414 // Kept for the next metadata editor restore.
    private string _metadataJson = "{}";
#pragma warning restore CS0414
    private KBFeatureReadinessSmokeTestDto? _ragSmokeResult;
    private KBStorageStatusDto? _storageStatus;
    private KBProjectDto? _selectedProject;

    [SupplyParameterFromQuery(Name = "projectId")]
    public Guid? QueryProjectId { get; set; }

    private bool _aiAvailable;
    private string? _aiUnavailableDetail;
    private string _resolvedHooshvareKey = PlatformHooshvareKeys.HelpDeskKbArticleEditor;
    private bool _aiSessionLoaded;
    private bool _canUseAi;
    private bool _publishDenied;
    private bool _editDenied;
    private bool _hasPendingPublication;
    private string _hooshvareDisplayName = string.Empty;
    private string? _configuredWorkspaceName;
    private string _sessionContextSummary = string.Empty;
    private List<string> _shortcutPrompts = new();
    private readonly ChatMessengerState _hooshvareState = new();
    private EditorAiSessionDto? _aiSession;
    private string _editorModeTab = "edit";
    private bool _metadataExpanded;
    private bool _allowUserModelSelection;
    private bool _allowComposerEmoji = true;
    private bool _allowComposerAudio;
    private bool _allowComposerAttachment;
    private bool _allowComposerContext;
    private Guid? _modelConfigurationId;
    private Guid? _activeHubSessionId;
    private bool _hubEventsBound;
    private bool _hooshvareRailPinned;
    private string? _hooshvareReplyPreview;

    private bool IsCreateMode => !ArticleId.HasValue;

    private bool IsArchived => _article?.Status == ArticleStatus.Archived;
    // sufi-chain#457: set once a create succeeded so the NavigationLock lets the editor move to /edit
    // without a discard prompt; cleared when the edit route has loaded the saved article.
    private bool _leavingAfterCreate;
    private bool _initialized;
    private Guid? _initializedArticleId;
    // HDK-08: a failed load leaves an empty editor. It must not say "Saved" and must not save.
    private bool _loadFailed;
    // HDK-08: a language with no translation starts empty and has nothing saved yet.
    private bool _isNewTranslation;
    private ISettingProvider? _settingProvider;
    private ISettingProvider SettingProvider => LazyGetRequiredService(ref _settingProvider);

    private bool IsDirty =>
        !_leavingAfterCreate && (
        !string.Equals(_content, _loadedContent, StringComparison.Ordinal) ||
        !string.Equals(_title, _article?.Title ?? string.Empty, StringComparison.Ordinal) ||
        !TagsEqual(_articleTags, _loadedArticleTags));
    private ArticleEditorSaveState SaveState => ArticleEditorSaveStateResolver.Resolve(
        _loadFailed,
        IsCreateMode || _isNewTranslation,
        IsDirty);
    private string SaveStateText => SaveState switch
    {
        ArticleEditorSaveState.LoadFailed => L["KnowledgeBase:ArticleLoadFailed"],
        ArticleEditorSaveState.NotSavedYet => L["KnowledgeBase:NotSavedYet"],
        ArticleEditorSaveState.Unsaved => L["KnowledgeBase:UnsavedChanges"],
        _ => L["KnowledgeBase:SavedState"]
    };
    private SbColor SaveStateColor => SaveState switch
    {
        ArticleEditorSaveState.LoadFailed => SbColor.Danger,
        ArticleEditorSaveState.Unsaved => SbColor.Warning,
        _ => SbColor.Muted
    };
    private bool SaveBlocked => IsArchived || _loadFailed;
    private bool ShowHooshvare => !IsCreateMode;
    private bool IsEditTab => string.Equals(_editorModeTab, "edit", StringComparison.Ordinal);
    private string EditorShellClass =>
        ShowHooshvare
            ? (_hooshvareRailPinned
                ? "kb-editor-shell kb-editor-shell--with-hooshvare kb-editor-shell--rail-pinned"
                : "kb-editor-shell kb-editor-shell--with-hooshvare")
            : "kb-editor-shell";
    private string MetadataPanelClass =>
        _metadataExpanded
            ? "kb-editor-metadata kb-editor-metadata--expanded"
            : "kb-editor-metadata";
    private bool CanUseAi => _canUseAi;
    private bool _canRestoreVersion;
    private bool _canViewHistory;
   private Guid? ProjectId => Guid.TryParse(_projectIdText, out var projectId) ? projectId : null;
    private Guid? CategoryId => Guid.TryParse(_categoryIdText, out var categoryId) ? categoryId : null;
    private string EditorDirection => IsRtlLanguage(_languageCode) ? "rtl" : "ltr";
    private bool HasContentEditingWorkspace => HasWorkspace(HelpDeskAiWorkspacePurpose.ContentEditing);
    private bool HasRagWorkspace => HasWorkspace(HelpDeskAiWorkspacePurpose.RagIndexing);
    private bool IsToolDrawerOpen => _activeTool is EditorTool.Media or EditorTool.Versions or EditorTool.Rag;
    private IReadOnlyList<HelpDeskProjectLanguageDto> ProjectLanguageOptions => _selectedProject?.Languages ?? [];
    private string ToolDrawerTitle => _activeTool switch
    {
        EditorTool.Media => L["KnowledgeBase:ArticleFiles"],
        EditorTool.Versions => L["KnowledgeBase:Versions"],
        EditorTool.Rag => L["KnowledgeBase:Rag"],
        _ => string.Empty
    };

    protected bool ShowStorageStatus =>
        _selectedProject != null &&
        _selectedProject.StorageType is StorageType.LocalOnly or StorageType.GitBacked;

    protected override async Task OnInitializedAsync()
    {
        _metadataExpanded = IsCreateMode;
        _publishDenied = !await IsGrantedAsync(KnowledgeBasePermissions.Articles.Publish);
        _editDenied = !await IsGrantedAsync(KnowledgeBasePermissions.Articles.Edit);
        _canRestoreVersion = await IsGrantedAsync(KnowledgeBasePermissions.Articles.Restore);
        _canViewHistory = await IsGrantedAsync(KnowledgeBasePermissions.Articles.ViewHistory);
        PageLayout.Title = IsCreateMode ? L["KnowledgeBase:CreateArticle"] : L["KnowledgeBase:EditArticle"];
        ToolbarActionService.AiRequested += OpenAiToolAsync;
        ToolbarActionService.MediaRequested += OpenMediaToolAsync;
        ToolbarActionService.ImportRequested += OpenImportDialogAsync;
        ToolbarActionService.VersionsRequested += OpenVersionsToolAsync;
        BindHubEvents();
        await LoadProjectsAsync();
        if (!IsCreateMode)
        {
            await LoadArticleAsync();
        }
        else if (_categories.Count == 0)
        {
            await LoadCategoriesAsync();
        }

        await LoadStorageStatusAsync();
        SyncToolbarActionState();
        await ApplyArticleHooshvareFeatureAsync();
        if (_canUseAi)
        {
            await LoadAiSessionAsync();
        }

        try
        {
            _publicArticleBase = await PublicUrls.ResolveBaseAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "Could not resolve the public knowledge-base origin.");
        }

        _initializedArticleId = ArticleId;
        _initialized = true;
    }

    protected override async Task OnParametersSetAsync()
    {
        // sufi-chain#457: /create and /{id}/edit are the same component, so after a create the router keeps this
        // instance and only sets ArticleId. Load the saved article here so the edit page is clean and complete.
        await base.OnParametersSetAsync();
        if (!_initialized || _initializedArticleId == ArticleId || !ArticleId.HasValue)
        {
            return;
        }

        _initializedArticleId = ArticleId;
        _metadataExpanded = false;
        PageLayout.Title = L["KnowledgeBase:EditArticle"];
        await LoadArticleAsync();
        _leavingAfterCreate = false;
        await LoadStorageStatusAsync();
        SyncToolbarActionState();
        await ApplyArticleHooshvareFeatureAsync();
        if (_canUseAi)
        {
            await LoadAiSessionAsync();
        }
    }

    private async Task LoadStorageStatusAsync()
    {
        if (!ProjectId.HasValue || !ShowStorageStatus)
        {
            _storageStatus = null;
            return;
        }

        try
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                _storageStatus = await StorageAdminAppService.GetStatusAsync(ProjectId);
            }, LoadingKeys.Storage);
        }
        catch
        {
            _storageStatus = null;
        }
    }

    private async Task LoadProjectsAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await ProjectAppService.GetListAsync(new GetKBProjectsInput
            {
                MaxResultCount = 100,
                IsActive = true
            });
            _projects = result.Items;
            if (IsCreateMode && string.IsNullOrWhiteSpace(_projectIdText))
            {
                var selected = KnowledgeBaseEditorProjects.SelectCreateProject(
                    _projects.Select(project => project.Id).ToList(),
                    QueryProjectId);
                if (selected.HasValue)
                {
                    await OnProjectChangedAsync(selected.Value.ToString());
                }
            }
        }, LoadingKeys.LoadProjects);
    }

    private async Task LoadArticleAsync()
    {
        if (!ArticleId.HasValue)
        {
            return;
        }

        // HDK-08: cleared only when the article was read. A failed load shows an error state,
        // keeps the editor empty and blocks saving, so nothing replaces the saved body.
        _loadFailed = true;
        await ExecuteWithLoadingAsync(async () =>
        {
            // Pass null so the app service resolves the project's primary language
            // when no language has been explicitly selected yet.
            var languageParam = string.IsNullOrWhiteSpace(_languageCode) ? null : _languageCode;
            _article = await ArticleAppService.GetAsync(ArticleId.Value, languageParam);
            _title = _article.Title;
            (PageLayout as IPageTrail).SetEntity(_title);
            _slug = _article.Slug;
            _content = _article.Content;
            _loadedContent = _article.Content;
            _languageCode = _article.LanguageCode;
            _projectIdText = _article.ProjectId.ToString();
            await LoadCategoriesAsync();
            _categoryIdText = _article.CategoryId.ToString();
            _visibility = _article.Visibility.ToString();
            _hasPendingPublication = _article.HasPendingPublication;
            await LoadVersionsAsync();
           await LoadArticleTagsAsync();
           await LoadSelectedProjectAsync();
           SyncToolbarActionState();
            _isNewTranslation = false;
            _loadFailed = false;
       }, LoadingKeys.LoadArticle);
   }

    private async Task RetryLoadAsync()
    {
        await LoadArticleAsync();
        if (_loadFailed)
        {
            return;
        }

        await LoadStorageStatusAsync();
        SyncToolbarActionState();
    }

    private async Task ApplyArticleHooshvareFeatureAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBaseArticleHooshvare))
        {
            _canUseAi = false;
            _aiAvailable = false;
            _aiUnavailableDetail = L["KnowledgeBase:ArticleHooshvareFeatureDisabled", HelpDeskFeatures.Names.KnowledgeBaseArticleHooshvare];
            ToolbarActionService.CanUseAi = false;
        }
    }

    private async Task LoadAiSessionAsync()
    {
        if (!ArticleId.HasValue || !HasContentEditingWorkspace)
        {
            return;
        }

        if (_aiSessionLoaded && _aiSessionArticleId == ArticleId)
        {
            return;
        }

        try
        {
            _aiSession = await EditorAiAppService.FindAssistantSessionAsync(ArticleId.Value);
            if (_aiSession == null)
            {
                _aiSessionLoaded = true;
                _aiSessionArticleId = ArticleId;
                return;
            }
            var messages = await EditorAiAppService.GetMessagesAsync(new GetEditorAiMessagesInput
            {
                SessionId = _aiSession.SessionId,
                MaxResultCount = 50
            });
            _hooshvareState.Messages = messages.Items
                .OrderBy(message => message.CreationTime)
                .Select(MapEditorAiMessageToChatMessage)
                .ToList();

            _hooshvareDisplayName = string.IsNullOrWhiteSpace(_aiSession.HooshvareName)
                ? L["KnowledgeBase:AiHooshvare"].Value
                : _aiSession.HooshvareName;
            _configuredWorkspaceName = _aiSession.WorkspaceName;
            _hooshvareState.SelectSession(_aiSession.SessionId);
            _hooshvareState.SelectedSession = await ChatSessionAppService.GetAsync(_aiSession.SessionId);
            await LoadComposerCapabilitiesAsync(_aiSession.SessionId);
            await LoadHooshvareCatalogOptionsAsync();
            await JoinHooshvareHubAsync(_aiSession.SessionId);
            _aiSessionLoaded = true;
            _aiSessionArticleId = ArticleId;
            _aiUnavailableDetail = null;
            UpdateSessionContextSummary();
            _hooshvareState.NotifyStateChanged();
        }
        catch (Exception ex)
        {
            Logger.LogException(ex);
            _aiUnavailableDetail = TryDescribeArticleEditorAiFailure(ex) ?? L["KnowledgeBase:AiUnavailable"];
            _aiAvailable = false;
            _aiSessionArticleId = ArticleId;
            if (ex is BusinessException business && IsArticleEditorHooshvareFailure(business.Code))
            {
                ToolbarActionService.CanUseAi = false;
                return;
            }

            await Message.ErrorAsync(_aiUnavailableDetail);
            await ClearAiStateAsync();
        }
    }

    private string? TryDescribeArticleEditorAiFailure(Exception exception)
    {
        // HDK-08: a turn that ran out of its wait names the timeout instead of a generic failure.
        if (ArticleEditorAiTurn.IsTimeout(exception))
        {
            return L["KnowledgeBase:AiReplyTimedOut"];
        }

        if (exception is not BusinessException business ||
            !IsArticleEditorAiFailure(business.Code))
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(business.Message) ||
               string.Equals(business.Message, business.Code, StringComparison.Ordinal)
            ? L["KnowledgeBase:AiUnavailable"]
            : business.Message;
    }

    private async Task<TimeSpan> AiTurnTimeoutAsync()
    {
        var raw = await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.ResponseWaitSeconds);
        return ArticleEditorAiTurn.ResolveTimeout(raw);
    }

    private async Task JoinHooshvareHubQuietlyAsync(Guid sessionId)
    {
        try
        {
            await JoinHooshvareHubAsync(sessionId);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Joining the KB editor AI session {SessionId} failed.", sessionId);
            _activeHubSessionId = null;
        }
    }

    private static bool IsArticleEditorAiFailure(string? code)
    {
        // HDK-08: the missing-workspace refusal is a configuration reason, so it keeps its own text.
        return IsArticleEditorHooshvareFailure(code) || code == KnowledgeBaseErrorCodes.AiWorkspaceNotConfigured;
    }

    private static bool IsArticleEditorHooshvareFailure(string? code)
    {
        return code is KnowledgeBaseErrorCodes.ArticleHooshvareFeatureDisabled
            or KnowledgeBaseErrorCodes.ArticleHooshvareNotSeeded
            or KnowledgeBaseErrorCodes.ArticleHooshvareNotBound;
    }

    private async Task LoadCategoriesAsync()
    {
        _categoryIdText = string.Empty;
        if (!ProjectId.HasValue)
        {
            _categories = Array.Empty<MenuItemTreeDto>();
            return;
        }

        try
        {
            var tree = await CategoryAppService.GetEditorCategoryTreeAsync(ProjectId.Value);
            _categories = Flatten(tree.Select(ToMenuItem)).ToList();
            _categoryIdText = _categories.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Knowledge base categories could not be loaded for project {ProjectId}.", ProjectId);
            _categories = Array.Empty<MenuItemTreeDto>();
        }
    }

    private static string CategoryLabel(MenuItemTreeDto category) =>
        KnowledgeBaseCategoryLabels.Resolve(category.DisplayName, category.Slug, category.Name);

    private async Task HandleEditorShortcutAsync(string shortcut)
    {
        if (string.Equals(shortcut, "save", StringComparison.OrdinalIgnoreCase))
        {
            await SaveDraftAsync();
            return;
        }
    }

    private Task OnContentChanged(string? value)
    {
        _content = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private async Task SaveDraftAsync()
    {
        if (IsArchived || _editDenied)
        {
            return;
        }

        // HDK-08: an editor whose article did not load must not save over the stored article.
        if (_loadFailed)
        {
            await Message.ErrorAsync(L["KnowledgeBase:ArticleLoadFailed"]);
            return;
        }

        if (!await ValidateEditorAsync())
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            if (IsCreateMode)
            {
                var created = await ArticleAppService.CreateAsync(new CreateKBArticleDto
                {
                    ProjectId = ProjectId!.Value,
                    CategoryId = CategoryId!.Value,
                    Title = _title,
                    Slug = _slug,
                    Content = _content,
                    LanguageCode = _languageCode,
                    Visibility = GetVisibility()
                });

                if (_articleTags.Count > 0)
                {
                    await ArticleTagAppService.SyncTagsAsync(created.Id, new SyncKBArticleTagsInput
                    {
                        TagIds = _articleTags.Select(x => x.Id).ToList()
                    });
                }

                // sufi-chain#457: the article is saved, so leave /create first (no "unsaved changes" state and no
                // discard prompt), then confirm the save on the edit page.
                _leavingAfterCreate = true;
                NavigationManager.NavigateTo($"/panel/works/kb/articles/{created.Id}/edit");
                await Message.SuccessAsync(L["KnowledgeBase:ArticleCreated"]);
                return;
            }

            await ArticleAppService.UpdateAsync(ArticleId!.Value, new UpdateKBArticleDto
            {
                LanguageCode = _languageCode,
                Title = _title,
                Slug = _slug,
                Content = _content,
                CategoryId = CategoryId,
                Visibility = GetVisibility(),
                CommitMessage = L["KnowledgeBase:SavedFromAdminEditor"]
            });

            await ArticleTagAppService.SyncTagsAsync(ArticleId.Value, new SyncKBArticleTagsInput
            {
                TagIds = _articleTags.Select(x => x.Id).ToList()
            });

            _loadedContent = _content;
            _loadedArticleTags = _articleTags.ToList();
            await Message.SuccessAsync(L["KnowledgeBase:ArticleUpdated"]);
            await LoadArticleAsync();
            await LoadStorageStatusAsync();
        }, LoadingKeys.SaveDraft);
    }

    private async Task PublishAsync()
    {
        if (IsCreateMode || !ArticleId.HasValue || _loadFailed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ArticleAppService.PublishAsync(ArticleId.Value, new PublishKBArticleDto
            {
                CommitMessage = L["KnowledgeBase:PublishedFromAdminEditor"]
            });
            await Message.SuccessAsync(L["KnowledgeBase:ArticlePublished"]);
            await LoadArticleAsync();
            await LoadStorageStatusAsync();
        }, LoadingKeys.Publish);
    }

    private async Task OpenImportDialogAsync()
    {
        _importDialogOpen = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnImportDialogOpenChangedAsync(bool value)
    {
        _importDialogOpen = value;
        await InvokeAsync(StateHasChanged);
    }

    private async Task ImportMarkdownAsync(KBImportedFileDto importedFile)
    {
        await InsertMarkdownAsync(importedFile.Markdown);
        _importDialogOpen = false;
        await InvokeAsync(StateHasChanged);
    }

    private Task InsertAttachmentMarkdownAsync(string markdown) => InsertMarkdownAsync(markdown);

    private Task InsertImagePlaceholderAsync() =>
        InsertMarkdownAsync("\n![alt text](https://example.com/image.png)\n");

    private Task InsertLinkPlaceholderAsync() =>
        InsertMarkdownAsync("[link text](https://example.com)");

    private async Task InsertMarkdownAsync(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return;
        }

        if (_articleEditor != null)
        {
            await _articleEditor.InsertContentAsync(markdown, SbContentFormat.Markdown);
            return;
        }

        if (!string.IsNullOrWhiteSpace(_content) && !_content.EndsWith("\n", StringComparison.Ordinal))
        {
            _content += "\n\n";
        }

        _content += markdown;
    }

    private async Task RefreshStorageStatusAsync()
    {
        await LoadStorageStatusAsync();
        await Message.SuccessAsync(L["KnowledgeBase:StorageStatusRefreshed"]);
    }

    private Task BackToListAsync()
    {
        NavigationManager.NavigateTo("/panel/works/kb/articles");
        return Task.CompletedTask;
    }

    private async Task ConfirmInternalNavigationAsync(LocationChangingContext context)
    {
        if (!IsDirty)
        {
            return;
        }

        if (!await Message.ConfirmAsync(L["KnowledgeBase:DiscardUnsavedChanges"]))
        {
            context.PreventNavigation();
        }
    }

    private async Task SendHooshvareMessageAsync(ChatComposerSendRequest request)
    {
        if (!CanUseAi || !_aiAvailable || !ArticleId.HasValue || !ProjectId.HasValue)
        {
            return;
        }

        if (_aiSession == null)
        {
            _aiSession = await EditorAiAppService.GetOrCreateAssistantSessionAsync(ArticleId.Value);
            _hooshvareState.SelectSession(_aiSession.SessionId);
        }

        // HDK-08: join so a reply that arrives after the wait limit still shows in the editor.
        await JoinHooshvareHubQuietlyAsync(_aiSession.SessionId);

        await ExecuteWithLoadingAsync(async () =>
        {
            var prompt = request.Body;
            // Capture the editor selection before the round trip so the reply is
            // applied to the range the user was looking at when they asked.
            var selection = await CaptureEditorSelectionAsync();
            var hasSelection = HasEditorTextSelection(selection);
            var selectedMarkdown = hasSelection
                ? selection!.Text
                : _content;
            var input = new SendEditorAiMessageInput
            {
                ArticleId = ArticleId.Value,
                ProjectId = ProjectId.Value,
                SessionId = _aiSession.SessionId,
                VersionId = ResolveEditorVersionId(),
                LanguageCode = _languageCode,
                Action = ResolveAiAction(prompt),
                Message = prompt,
                ArticleTitle = _title,
                ArticleSlug = _slug,
                ArticleContent = _content,
                SelectedMarkdown = selectedMarkdown,
                SelectionStart = hasSelection ? (int?)selection!.From : null,
                SelectionEnd = hasSelection ? (int?)selection!.To : null
            };

            AddLocalMessage(prompt, ChatMessageSenderKind.Operator);
            _hooshvareReplyPreview = null;
            _hooshvareState.ClearDraft();
            _hooshvareState.ClearAiProgress();
            _hooshvareState.IsWaitingForAiResponse = true;
            _hooshvareState.NotifyStateChanged();

            EditorAiMessageDto result;
            try
            {
                result = await ArticleEditorAiTurn.WaitAsync(
                    EditorAiAppService.SendMessageAsync(input),
                    await AiTurnTimeoutAsync(),
                    Logger);
            }
            catch (Exception ex)
            {
                _hooshvareState.FailAiResponse(
                    TryDescribeArticleEditorAiFailure(ex) ?? L["KnowledgeBase:AiReplyFailed"].Value,
                    _aiSession.SessionId);
                Logger.LogException(ex);
                return;
            }

            AddLocalMessage(result.Content, ChatMessageSenderKind.Assistant, result.Id);
            var appliedInline = await PresentDocumentSuggestionsAsync(result, selection);
            if (!appliedInline && !string.IsNullOrWhiteSpace(result.Content))
            {
                // Plain answers have no inline diff; surface them in the bubble so the
                // user sees the reply without opening the conversation rail.
                _hooshvareReplyPreview = result.Content;
            }

            _hooshvareState.IsWaitingForAiResponse = false;
            UpdateSessionContextSummary();
            _hooshvareState.NotifyStateChanged();
        }, LoadingKeys.Ai);
    }

    private Guid? ResolveEditorVersionId()
    {
        var languageMatches = _versions
            .Where(version =>
                string.IsNullOrWhiteSpace(_languageCode) ||
                string.Equals(version.LanguageCode, _languageCode, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(version => version.VersionNumber)
            .ToList();

        return languageMatches.FirstOrDefault()?.Id
            ?? _versions.OrderByDescending(version => version.VersionNumber).FirstOrDefault()?.Id;
    }

    private static bool HasEditorTextSelection(SbEditorSelection? selection)
    {
        return selection != null &&
               selection.From != selection.To &&
               !string.IsNullOrWhiteSpace(selection.Text);
    }

    private async Task<SbEditorSelection?> CaptureEditorSelectionAsync()
    {
        if (_articleEditor == null || !string.Equals(_editorModeTab, "edit", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            return await _articleEditor.GetSelectionAsync();
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Reading the KB article editor selection failed.");
            return null;
        }
    }

    private async Task<bool> PresentDocumentSuggestionsAsync(EditorAiMessageDto result, SbEditorSelection? selection)
    {
        if (_articleEditor == null ||
            !result.RequiresDiffReview ||
            string.IsNullOrWhiteSpace(result.SuggestedMarkdown))
        {
            return false;
        }

        var hasSelection = HasEditorTextSelection(selection);
        var suggestion = new SbEditorSuggestion
        {
            Id = result.Id.ToString("N"),
            Kind = "replace",
            From = hasSelection ? selection!.From : 1,
            To = hasSelection ? selection!.To : 0,
            InsertText = result.SuggestedMarkdown,
            DeleteText = hasSelection
                ? selection!.Text
                : result.OriginalMarkdown ?? _content
        };

        await _articleEditor.ShowSuggestionsAsync([suggestion]);
        return true;
    }

    private Task DismissHooshvareReplyPreviewAsync()
    {
        _hooshvareReplyPreview = null;
        return InvokeAsync(StateHasChanged);
    }

    private Task OpenHooshvareConversationAsync()
    {
        _hooshvareReplyPreview = null;
        _hooshvareRailPinned = true;
        return InvokeAsync(StateHasChanged);
    }

    private Task OnHooshvareRailPinnedChangedAsync(bool pinned)
    {
        _hooshvareRailPinned = pinned;
        return InvokeAsync(StateHasChanged);
    }

    private Guid AddLocalMessage(string body, ChatMessageSenderKind senderKind, Guid? messageId = null)
    {
        var id = messageId ?? Guid.NewGuid();
        if (_hooshvareState.Messages.Any(item => item.Id == id))
        {
            return id;
        }

        _hooshvareState.Messages.Add(new ChatMessageDto
        {
            Id = id,
            SessionId = _aiSession?.SessionId ?? Guid.Empty,
            Body = body,
            SenderKind = senderKind,
            SenderUserId = senderKind == ChatMessageSenderKind.Operator ? CurrentUser.Id : null,
            CreationTime = DateTime.UtcNow
        });
        _hooshvareState.NotifyStateChanged();
        return id;
    }

    private static ChatMessageDto MapEditorAiMessageToChatMessage(EditorAiMessageDto message)
    {
        var senderKind = Enum.TryParse<ChatMessageSenderKind>(message.SenderKind, ignoreCase: true, out var parsed)
            ? parsed
            : (string.Equals(message.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                ? ChatMessageSenderKind.Assistant
                : ChatMessageSenderKind.Operator);

        return new ChatMessageDto
        {
            Id = message.Id,
            SessionId = message.SessionId,
            Body = message.Content,
            SenderKind = senderKind,
            CreationTime = message.CreationTime
        };
    }

    private async Task ApplyHooshvareShortcutAsync(string shortcut)
    {
        _hooshvareState.DraftMessage = $"{shortcut}: ";
        _hooshvareState.NotifyStateChanged();
        await InvokeAsync(StateHasChanged);
    }

    private void UpdateSessionContextSummary()
    {
        _sessionContextSummary = L["KnowledgeBase:AiSessionContext", _hooshvareState.Messages.Count];
    }

    private async Task InitializeHooshvareSessionAsync()
    {
        if (!_aiSessionLoaded && ArticleId.HasValue && HasContentEditingWorkspace)
        {
            await LoadAiSessionAsync();
        }
    }

    private async Task SelectVersionAsync(int versionNumber)
    {
        if (!ArticleId.HasValue)
        {
            return;
        }

        var version = await VersionAppService.GetVersionAsync(ArticleId.Value, versionNumber);
        _selectedVersion = _versions.FirstOrDefault(x => x.VersionNumber == versionNumber);
        _selectedVersionContent = version.Content;
    }

    private async Task RestoreVersionAsync(int versionNumber)
    {
        if (!ArticleId.HasValue)
        {
            return;
        }

        if (!await Message.ConfirmAsync(L["KnowledgeBase:ConfirmRestoreVersion"]))
        {
            return;
        }

        await VersionAppService.RestoreAsync(ArticleId.Value, versionNumber);
        await Message.SuccessAsync(L["KnowledgeBase:VersionRestored"]);
        await LoadArticleAsync();
    }

    private async Task RetryIndexingAsync()
    {
        if (!ArticleId.HasValue || !HasRagWorkspace)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await IndexingStatusAppService.RetryAsync(ArticleId.Value);
            await Message.SuccessAsync(L["KnowledgeBase:IndexingRequested"]);
            await LoadArticleAsync();
        }, LoadingKeys.Rag);
    }

    private async Task RunRagSmokeTestAsync()
    {
        if (!ArticleId.HasValue || !ProjectId.HasValue || !HasRagWorkspace)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _ragSmokeResult = await RagSmokeTestAppService.RunAsync(ProjectId.Value, ArticleId.Value, string.IsNullOrWhiteSpace(_title) ? "knowledge base" : _title);
        }, LoadingKeys.RagSmoke);
    }

    private async Task<bool> ValidateEditorAsync()
    {
        if (string.IsNullOrWhiteSpace(_title))
        {
            await Message.ErrorAsync(L["KnowledgeBase:TitleRequired"]);
            return false;
        }

        if (string.IsNullOrWhiteSpace(_content))
        {
            await Message.ErrorAsync(L["KnowledgeBase:ContentRequired"]);
            return false;
        }

        if (!ProjectId.HasValue || !CategoryId.HasValue)
        {
            await Message.ErrorAsync(L["KnowledgeBase:ProjectAndCategoryRequired"]);
            return false;
        }

        return true;
    }

    private ArticleVisibility GetVisibility()
    {
        return Enum.TryParse<ArticleVisibility>(_visibility, out var visibility) ? visibility : ArticleVisibility.Public;
    }

    private async Task OnProjectChangedAsync(string? value)
    {
        _projectIdText = value ?? string.Empty;
        await ClearAiStateAsync();

        var project = _projects.FirstOrDefault(x => x.Id.ToString() == _projectIdText);
        if (project != null && IsCreateMode)
        {
            _languageCode = project.DefaultLanguage;
            _categoryIdText = string.Empty;
        }

        // In edit mode, reset language so the app service uses the project's primary
        // (the full detail fetch after LoadSelectedProjectAsync will populate it).
        if (!IsCreateMode)
        {
            _languageCode = string.Empty;
        }

        await LoadSelectedProjectAsync();
        ResetUnavailableTool();
        await LoadCategoriesAsync();
        await LoadStorageStatusAsync();
        SyncToolbarActionState();
    }

    private async Task OnLanguageChangedAsync(string? value)
    {
        var nextLanguage = value ?? string.Empty;
        if (string.Equals(_languageCode, nextLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!IsCreateMode && ArticleId.HasValue && !string.IsNullOrWhiteSpace(nextLanguage))
        {
            if (IsDirty && !await Message.ConfirmAsync(L["KnowledgeBase:DiscardUnsavedChanges"]))
            {
                await InvokeAsync(StateHasChanged);
                return;
            }

            _languageCode = nextLanguage;
            await ExecuteWithLoadingAsync(async () =>
            {
                _article = await ArticleAppService.GetAsync(ArticleId.Value, _languageCode);
                var view = ArticleLanguageSwitch.Resolve(
                    nextLanguage,
                    _article.LanguageCode,
                    _article.Title,
                    _article.Slug,
                    _article.Content);
                _title = view.Title;
                _slug = view.Slug;
                _content = view.Content;
                _loadedContent = view.Content;
                _languageCode = view.LanguageCode;
                _hasPendingPublication = view.IsNew ? false : _article.HasPendingPublication;
                 _isNewTranslation = view.IsNew;
                await LoadVersionsAsync();
                await LoadArticleTagsAsync();
                SyncToolbarActionState();
            }, LoadingKeys.LoadArticle);
            return;
        }

        _languageCode = nextLanguage;
    }

    private string GetLanguageOptionText(HelpDeskProjectLanguageDto language)
    {
        return string.IsNullOrWhiteSpace(language.DisplayName)
            ? language.LanguageCode
            : $"{language.DisplayName} ({language.LanguageCode})";
    }

    private void EnsureLanguageMatchesProject()
    {
        if (ProjectLanguageOptions.Count == 0)
        {
            return;
        }

        if (ProjectLanguageOptions.Any(x => string.Equals(x.LanguageCode, _languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        _languageCode = !string.IsNullOrWhiteSpace(_selectedProject?.DefaultLanguage)
            ? _selectedProject.DefaultLanguage
            : ProjectLanguageOptions[0].LanguageCode;
    }

   private Task OpenAiToolAsync()
   {
        return OpenAiDialogAsync();
   }

   private Task OpenMediaToolAsync()
   {
       return SelectToolAsync(EditorTool.Media);
   }

   private Task OpenVersionsToolAsync()
   {
       return SelectToolAsync(EditorTool.Versions);
   }

    private void SyncToolbarActionState()
    {
        _canUseAi = !IsCreateMode && ArticleId.HasValue && ProjectId.HasValue && HasContentEditingWorkspace;
        _aiAvailable = _canUseAi;
        ToolbarActionService.CanUseAi = _canUseAi;
        ToolbarActionService.CanUseMedia = !IsCreateMode && ArticleId.HasValue;
        ToolbarActionService.CanImport = true;
        ToolbarActionService.CanViewVersions = !IsCreateMode && ArticleId.HasValue && _canViewHistory;
        ToolbarActionService.PublishDenied = _publishDenied && !IsCreateMode;
        ToolbarActionService.ArticleId = ArticleId;
        ToolbarActionService.ProjectId = ProjectId;
        ToolbarActionService.LanguageCode = _languageCode;
        ToolbarActionService.Title = _title;
        ToolbarActionService.VersionId = ResolveEditorVersionId();
        _editorRenderKey++;
    }

    private async Task OpenAiDialogAsync()
    {
        if (!_canUseAi)
        {
            await Message.ErrorAsync(L["KnowledgeBase:AiWorkspaceNotConfigured"]);
            return;
        }

        await InitializeHooshvareSessionAsync();
        await InvokeAsync(StateHasChanged);
    }

    private static EditorAiActionType ResolveAiAction(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return EditorAiActionType.Suggest;
        }

        var normalized = message.Trim().ToLowerInvariant();
        if (normalized.Contains("rewrite", StringComparison.Ordinal))
        {
            return EditorAiActionType.Rewrite;
        }

        if (normalized.Contains("summar", StringComparison.Ordinal))
        {
            return EditorAiActionType.Summarize;
        }

        if (normalized.Contains("translate", StringComparison.Ordinal))
        {
            return EditorAiActionType.Translate;
        }

        if (normalized.Contains("title", StringComparison.Ordinal))
        {
            return EditorAiActionType.GenerateTitle;
        }

        if (normalized.Contains("tag", StringComparison.Ordinal))
        {
            return EditorAiActionType.GenerateTags;
        }

        return EditorAiActionType.Suggest;
    }

    private async Task LoadVersionsAsync()
    {
        if (!ArticleId.HasValue || !_canViewHistory)
        {
            _versions = _article?.Versions ?? [];
            return;
        }

        var page = await VersionAppService.GetVersionsAsync(
            ArticleId.Value,
            new PagedAndSortedResultRequestDto { MaxResultCount = 100 });
        _versions = page.Items;
    }

   private async Task SelectToolAsync(EditorTool tool)
   {
       if (IsToolDisabled(tool))
       {
           return;
       }

       _activeTool = tool;
       if (tool == EditorTool.Versions && ArticleId.HasValue && _canViewHistory)
       {
           await LoadVersionsAsync();
       }

       await InvokeAsync(StateHasChanged);
   }

   private Task OnToolDrawerOpenChangedAsync(bool open)
   {
        if (!open)
       {
           _activeTool = EditorTool.None;
       }

       return Task.CompletedTask;
   }

    public void Dispose()
    {
        UnbindHubEvents();
        ToolbarActionService.AiRequested -= OpenAiToolAsync;
        ToolbarActionService.MediaRequested -= OpenMediaToolAsync;
        ToolbarActionService.ImportRequested -= OpenImportDialogAsync;
        ToolbarActionService.VersionsRequested -= OpenVersionsToolAsync;
        ToolbarActionService.ResetState();
    }

    public async ValueTask DisposeAsync()
    {
        UnbindHubEvents();
        await LeaveHooshvareHubAsync();
        Dispose();
    }

    private Task OnEditorModeTabChangedAsync(string? tab)
    {
        _editorModeTab = string.IsNullOrWhiteSpace(tab) ? "edit" : tab;
        return Task.CompletedTask;
    }

    private void ToggleMetadataExpanded()
    {
        _metadataExpanded = !_metadataExpanded;
    }

    private Task OnModelConfigurationIdChangedAsync(Guid? modelConfigurationId)
    {
        _modelConfigurationId = modelConfigurationId;
        return Task.CompletedTask;
    }

    private void BindHubEvents()
    {
        if (_hubEventsBound)
        {
            return;
        }

        HubClientService.MessageReceived += OnHooshvareMessageReceivedAsync;
        HubClientService.AssistantProgress += OnHooshvareAssistantProgressAsync;
        HubClientService.UsageLimitExceeded += OnHooshvareUsageLimitExceededAsync;
        HubClientService.Reconnected += OnHooshvareHubReconnectedAsync;
        _hubEventsBound = true;
    }

    private void UnbindHubEvents()
    {
        if (!_hubEventsBound)
        {
            return;
        }

        HubClientService.MessageReceived -= OnHooshvareMessageReceivedAsync;
        HubClientService.AssistantProgress -= OnHooshvareAssistantProgressAsync;
        HubClientService.UsageLimitExceeded -= OnHooshvareUsageLimitExceededAsync;
        HubClientService.Reconnected -= OnHooshvareHubReconnectedAsync;
        _hubEventsBound = false;
    }

    private async Task JoinHooshvareHubAsync(Guid sessionId)
    {
        if (_activeHubSessionId == sessionId)
        {
            return;
        }

        await LeaveHooshvareHubAsync();
        await HubClientService.EnsureConnectedAsync();
        if (!await HubClientService.JoinSessionAsync(sessionId))
        {
            return;
        }

        _activeHubSessionId = sessionId;
    }

    private async Task LeaveHooshvareHubAsync()
    {
        if (!_activeHubSessionId.HasValue)
        {
            return;
        }

        try
        {
            await HubClientService.LeaveSessionAsync(_activeHubSessionId.Value);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Leaving KB hooshvare hub session {SessionId} failed.", _activeHubSessionId);
        }

        _activeHubSessionId = null;
    }

    private async Task LoadComposerCapabilitiesAsync(Guid sessionId)
    {
        try
        {
            _hooshvareState.ComposerCapabilities = await ComposerCapabilitiesAppService.GetAsync(sessionId);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Composer capabilities unavailable for KB hooshvare session {SessionId}.", sessionId);
            _hooshvareState.ComposerCapabilities = null;
        }
    }

    private async Task LoadHooshvareCatalogOptionsAsync()
    {
        _allowUserModelSelection = false;
        _allowComposerEmoji = true;
        _allowComposerAudio = false;
        _allowComposerAttachment = false;
        _allowComposerContext = false;
        if (_aiSession == null)
        {
            return;
        }

        if (!ProjectId.HasValue)
        {
            return;
        }

        try
        {
            var hooshvare = await EditorAiAppService.GetArticleEditorHooshvareAsync(ProjectId.Value);
            if (!string.IsNullOrWhiteSpace(hooshvare.Key))
            {
                _resolvedHooshvareKey = hooshvare.Key;
            }

            _allowUserModelSelection = hooshvare.AllowUserModelSelection;
            _allowComposerEmoji = hooshvare.AllowComposerEmoji;
            _allowComposerAudio = hooshvare.AllowComposerAudio;
            _allowComposerAttachment = hooshvare.AllowComposerAttachment;
            _allowComposerContext = hooshvare.AllowComposerContext;
            if (!_aiSession.HooshvareId.HasValue || _aiSession.HooshvareId == Guid.Empty)
            {
                _aiSession.HooshvareId = hooshvare.Id;
            }

            if (!_aiSession.WorkspaceId.HasValue || _aiSession.WorkspaceId == Guid.Empty)
            {
                _aiSession.WorkspaceId = hooshvare.WorkspaceId;
            }

            if (string.IsNullOrWhiteSpace(_configuredWorkspaceName) && !string.IsNullOrWhiteSpace(hooshvare.WorkspaceName))
            {
                _configuredWorkspaceName = hooshvare.WorkspaceName;
            }

            _shortcutPrompts = HooshvareShortcutPromptsDocument
                .Resolve(hooshvare.ShortcutPromptsJson, CultureInfo.CurrentUICulture.Name, StringLocalizerFactory)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToList();
        }
        catch (BusinessException ex) when (IsArticleEditorHooshvareFailure(ex.Code))
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "KB article hooshvare catalog lookup failed for session {SessionId}.", _aiSession.SessionId);
        }
    }

    private Task OnHooshvareMessageReceivedAsync(ChatMessageDto message)
    {
        return InvokeAsync(() =>
        {
            if (_aiSession == null || message.SessionId != _aiSession.SessionId)
            {
                return;
            }

            if (message.SenderKind == ChatMessageSenderKind.Assistant)
            {
                if (_hooshvareState.IsWaitingForAiResponse)
                {
                    _hooshvareState.ClearAiProgress();
                    _hooshvareState.IsWaitingForAiResponse = false;
                }
            }

            if (_hooshvareState.Messages.All(item => item.Id != message.Id) &&
                !_hooshvareState.Messages.Any(item =>
                    item.SenderKind == message.SenderKind &&
                    string.Equals(item.Body, message.Body, StringComparison.Ordinal)))
            {
                _hooshvareState.Messages.Add(message);
            }

            _hooshvareState.NotifyStateChanged();
            StateHasChanged();
        });
    }

    private Task OnHooshvareAssistantProgressAsync(ChatAssistantProgressDto progress)
    {
        return InvokeAsync(() =>
        {
            if (_aiSession == null || progress.SessionId != _aiSession.SessionId)
            {
                return;
            }

            _hooshvareState.ApplyAssistantProgress(progress);
            StateHasChanged();
        });
    }

    private Task OnHooshvareUsageLimitExceededAsync(ChatUsageCheckResultDto result)
    {
        return InvokeAsync(() =>
        {
            _hooshvareState.ApplyUsageLimit(result);
            StateHasChanged();
        });
    }

    private Task OnHooshvareHubReconnectedAsync(string? _)
    {
        return InvokeAsync(RestoreHooshvareHubAfterReconnectAsync);
    }

    private async Task RestoreHooshvareHubAfterReconnectAsync()
    {
        if (_aiSession == null)
        {
            return;
        }

        _activeHubSessionId = null;
        await JoinHooshvareHubAsync(_aiSession.SessionId);
    }

   private bool IsToolDisabled(EditorTool tool)
   {
       return tool switch
       {
           EditorTool.Rag => IsCreateMode || !HasRagWorkspace,
           EditorTool.Versions => IsCreateMode || !ArticleId.HasValue || !_canViewHistory,
           _ => false
       };
   }

   private bool HasWorkspace(HelpDeskAiWorkspacePurpose purpose)
   {
       return _selectedProject?.AiWorkspaceAssignments.Any(x => x.Purpose == purpose && x.HooshvareId != Guid.Empty) == true;
   }

   private async Task LoadSelectedProjectAsync()
   {
       _selectedProject = null;
       if (!ProjectId.HasValue)
       {
           return;
       }

       try
       {
           _selectedProject = await ProjectAppService.GetAsync(ProjectId.Value);
       }
       catch
       {
           _selectedProject = null;
       }

       EnsureLanguageMatchesProject();

       if (!HasContentEditingWorkspace)
       {
           await ClearAiStateAsync();
       }

        // Refresh AI availability derived from the workspace assignment.
        _aiAvailable = HasContentEditingWorkspace;
   }

   private void ResetUnavailableTool()
   {
        if (IsToolDisabled(_activeTool))
       {
           _activeTool = EditorTool.None;
       }
   }

    private async Task ClearAiStateAsync()
    {
        await LeaveHooshvareHubAsync();
        _aiSession = null;
        _hooshvareState.Messages.Clear();
        _hooshvareState.ClearDraft();
        _hooshvareState.ComposerCapabilities = null;
        _hooshvareState.SelectedSession = null;
        _hooshvareState.SelectedSessionId = null;
        _allowUserModelSelection = false;
        _allowComposerEmoji = true;
        _allowComposerAudio = false;
        _allowComposerAttachment = false;
        _allowComposerContext = false;
        _modelConfigurationId = null;
        _aiSessionLoaded = false;
        _sessionContextSummary = string.Empty;
        _shortcutPrompts = new List<string>();
        _hooshvareReplyPreview = null;
        _hooshvareState.NotifyStateChanged();
    }

    private static bool IsRtlLanguage(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return false;
        }

        var normalized = languageCode.Split('-', StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();
        return normalized is "ar" or "fa" or "he" or "ur";
    }

    private string ShortCommit(string? commitHash)
    {
        return string.IsNullOrWhiteSpace(commitHash)
            ? string.Empty
            : commitHash[..Math.Min(12, commitHash.Length)];
    }

    private static MenuItemTreeDto ToMenuItem(PublicMenuItemTreeDto item) => new()
    {
        Id = item.Id,
        MenuId = item.MenuId,
        ParentId = item.ParentId,
        Name = item.Name,
        DisplayName = item.DisplayName,
        Slug = item.Slug,
        Children = item.Children.Select(ToMenuItem).ToList()
    };

    private static IEnumerable<MenuItemTreeDto> Flatten(IEnumerable<MenuItemTreeDto> items)
    {
        foreach (var item in items)
        {
            yield return item;
            foreach (var child in Flatten(item.Children))
            {
                yield return child;
            }
        }
    }

    private async Task LoadArticleTagsAsync()
    {
        _articleTags = new List<TagDto>();
        _loadedArticleTags = new List<TagDto>();

        if (!ArticleId.HasValue)
        {
            return;
        }

        try
        {
            var tags = await ArticleTagAppService.GetTagsAsync(ArticleId.Value);
            _articleTags = tags.ToList();
            _loadedArticleTags = tags.ToList();
        }
        catch
        {
            _articleTags = new List<TagDto>();
            _loadedArticleTags = new List<TagDto>();
        }
    }

    private Task OnArticleTagsChangedAsync(IReadOnlyList<TagDto> tags)
    {
        _articleTags = tags.ToList();
        return Task.CompletedTask;
    }

    private async Task<IEnumerable<TagDto>> SearchArticleTagsAsync(string filter)
    {
        return await ArticleTagAppService.SearchAsync(new SearchKBArticleTagsInput
        {
            Filter = filter,
            MaxResultCount = 20
        });
    }

    private async Task<TagDto?> CreateArticleTagAsync(string name)
    {
        return await ArticleTagAppService.CreateTagAsync(new CreateKBArticleTagDto
        {
            Name = name
        });
    }

    private static bool TagsEqual(IReadOnlyList<TagDto> left, IReadOnlyList<TagDto> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        var leftIds = left.Select(x => x.Id).OrderBy(x => x).ToList();
        var rightIds = right.Select(x => x.Id).OrderBy(x => x).ToList();
       return leftIds.SequenceEqual(rightIds);
   }

}
