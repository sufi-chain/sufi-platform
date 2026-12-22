using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Layout;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Authorization;
using SufiChain.SufiPlatform.Features;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Pages.AI.Hooshvare;

public partial class HooshvareEditorPage : AIHooshvareComponentBase
{
    public const string CatalogRoute = "/panel/admin/ai/hooshvare";
    public const string NewRoute = "/panel/admin/ai/hooshvare/new";

    private const int BasicsTab = 0;
    private const int InstructionsTab = 1;
    private const int CapabilitiesTab = 2;

    public static string EditRoute(Guid hooshvareId) => $"{CatalogRoute}/{hooshvareId:D}/edit";

    [Parameter]
    public Guid? HooshvareId { get; set; }

    [Inject]
    protected IPageLayout PageLayout { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    private bool _loading = true;
    private bool _formReady;
    private bool _loadStarted;
    private Guid? _loadedForId;
    private string? _appliedTitle;
    private bool _saving;
    private string? _formError;
    private bool _defaultsLoaded;
    private int _editorTabIndex;
    private int _capabilityValidationVersion;
    private Guid _editingId;
    private string? _nameError;
    private string? _workspaceError;
    private string? _instructionsError;
    private string _editDisplayName = string.Empty;
    private string _editSourceModule = string.Empty;
    private string? _editDescription;
    // Agent and Copilot kinds are temporarily unavailable; create defaults to Assistant.
    private HooshvareKind _editKind = HooshvareKind.Assistant;
    private string _editPurpose = string.Empty;
    private Guid _editWorkspaceId;
    private bool _editWorkspaceMissing;
    private bool _editIsEnabled = true;
    private bool _editIsPublic;
    private bool _editPersistChatSession;
    private string _editSystemPrompt = string.Empty;
    private int _editPromptVersion;
    private string? _editShortcutPromptsJson;
    private float? _editTemperature;
    private HooshvareRuntimeOptions _webOptions = new();
    private bool _webLimitsUnparseable;

    private void OnWebLimitsUnparseableChanged(bool unparseable) => _webLimitsUnparseable = unparseable;
    private bool _editUseRag;
    private string? _editRagTopKText;
    private string? _editRagMinSimilarityText;
    private string? _editRagArticleExpandMinSimilarityText;
    private string? _editRagArticleExpandMaxResultsText;
    private string? _editRagSourceName;
    private bool _editRagFilterByProjectId;
    private string? _editRagMetadataFiltersJson;
    private bool _editUseMcpTools;
    private List<string> _editAllowedMcpToolNames = [];
    private List<HooshvarePlaygroundMcpToolDto> _availableMcpTools = [];
    private bool _mcpToolsLoadFailed;
    private bool _editAllowUserModelSelection;
    private bool _editAllowComposerEmoji = true;
    private bool _editAllowComposerAudio;
    private bool _editAllowComposerAttachment;
    private bool _editAllowComposerContext;
    // sufi-chain#384 slice 5: per-agent tool scope. "Inherit" = the user's own permissions (stored as none).
    private string _editAgentToolScope = HooshvareAgentToolScopes.Inherit;
    // AGT-13 / #384: hide Agent binding UI while SufiAI.Hooshvare.Agents is off.
    private bool _agentsFeatureEnabled;
    private List<Guid> _editAllowedModelConfigurationIds = [];
    private List<AIModelConfigurationDto> _workspaceModelConfigurations = [];
    private bool _workspaceRoutesLoadFailed;
    private HooshvareRuntimeOptions _storedRuntimeOptions = new();
    private List<Guid> _editRagProjectIds = [];
    private List<HooshvarePlaygroundRagProjectDto> _availableRagProjects = [];
    private string? _ragProjectsLoadError;
    private string? _storedDisplayNameKey;
    private string? _storedSystemPromptKey;
    private string? _editLocalizationResourceName;
    private bool _editIsStatic;
    private bool _applyPlatformSeedOnSave;
    private IReadOnlyList<WorkspaceDto> _workspaces = Array.Empty<WorkspaceDto>();
    private IHooshvareDefinitionAppService? _definitionAppService;
    private IHooshvarePlaygroundAppService? _playgroundAppService;
    private IHooshvareRagProjectBindingAppService? _ragProjectBindingAppService;
    private IAIAppService? _aiAppService;
    private HooshvareBusinessLocalizationService? _businessLocalization;
    private IFeatureChecker? _featureChecker;

    protected bool IsCreate => !HooshvareId.HasValue || HooshvareId.Value == Guid.Empty;

    protected IHooshvareDefinitionAppService DefinitionAppService =>
        LazyGetRequiredService(ref _definitionAppService);

    protected IHooshvarePlaygroundAppService PlaygroundAppService =>
        LazyGetRequiredService(ref _playgroundAppService);

    protected IHooshvareRagProjectBindingAppService RagProjectBindingAppService =>
        LazyGetRequiredService(ref _ragProjectBindingAppService);

    protected IAIAppService AIAppService =>
        LazyGetRequiredService(ref _aiAppService);

    protected HooshvareBusinessLocalizationService BusinessLocalization =>
        LazyGetRequiredService(ref _businessLocalization);

    protected IFeatureChecker FeatureChecker =>
        LazyGetRequiredService(ref _featureChecker);

    protected string DisplayName
    {
        get => _editDisplayName;
        set
        {
            _editDisplayName = value ?? string.Empty;
            _nameError = null;
        }
    }

    private const int MinSelectableChatRoutes = 2;
    private string? _editTemperatureText;
    private bool _temperatureInvalid;

    private string ModelConfigurationsUrl =>
        $"/panel/admin/ai/workspaces/{_editWorkspaceId}/model-configurations";

    /// <summary>Empty = provider default (null is not sent). Never shows a fake 0.7.</summary>
    private void SetTemperature(float? value)
    {
        _editTemperature = value;
        _editTemperatureText = value?.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        _temperatureInvalid = false;
    }

    private void OnTemperatureTextChanged(string? text)
    {
        _editTemperatureText = text;
        _temperatureInvalid = !TryParseTemperature(text, out var value);
        if (!_temperatureInvalid)
        {
            _editTemperature = value;
        }
    }

    /// <summary>Empty is valid (provider default). Accepts Latin/Persian/Arabic digits and «٫» or «.».</summary>
    internal static bool TryParseTemperature(string? text, out float? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var normalized = new System.Text.StringBuilder(text.Length);
        foreach (var c in text.Trim())
        {
            normalized.Append(c switch
            {
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
                '\u066B' or '/' or ',' => '.',
                _ => c
            });
        }

        if (!float.TryParse(normalized.ToString(), System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            || parsed is < 0f or > 2f)
        {
            return false;
        }

        value = parsed;
        return true;
    }

    private static string ToLocalDigits(int number)
    {
        var text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa"
            ? string.Concat(text.Select(c => char.IsAsciiDigit(c) ? (char)('\u06F0' + (c - '0')) : c))
            : text;
    }

    protected string? NamePlaceholder =>
        IsCreate ? L["Hooshvare:CreateNamePlaceholder"].Value : null;

    protected string? InstructionsPlaceholder =>
        IsCreate ? L["Hooshvare:CreateInstructionsPlaceholder"].Value : null;

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        if (_loadStarted && _loadedForId == HooshvareId)
        {
            return;
        }

        _loadStarted = true;
        _loadedForId = HooshvareId;
        ApplyPageTitle();
        await LoadEditorAsync();
    }

    protected virtual void Cancel()
    {
        Navigation.NavigateTo(CatalogRoute);
    }

    private void ApplyPageTitle()
    {
        var title = !IsCreate && !string.IsNullOrWhiteSpace(_editDisplayName)
            ? _editDisplayName.Trim()
            : IsCreate ? L["Hooshvare:Create"].Value : L["Hooshvare:Edit"].Value;
        if (string.Equals(_appliedTitle, title, StringComparison.Ordinal))
        {
            return;
        }

        _appliedTitle = title;
        PageLayout.Title = title;
    }

    private async Task LoadEditorAsync()
    {
        if (IsDisposed)
        {
            return;
        }

        var requestedId = HooshvareId;
        _loadedForId = requestedId;
        _loading = true;
        _formReady = false;
        ApplyPageTitle();

        try
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                _agentsFeatureEnabled = await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents);
                var workspaceResult = await WorkspaceAppService.GetLookupAsync();
                if (IsDisposed || HooshvareId != requestedId)
                {
                    return;
                }

                _workspaces = workspaceResult.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
            }, operationKey: "editor-workspaces", loadingBehavior: LoadingBehavior.None);

            if (IsDisposed || HooshvareId != requestedId)
            {
                return;
            }

            if (IsCreate)
            {
                InitializeCreate();
                await LoadWorkspaceRoutesAsync(_editWorkspaceId);
                await LoadRagProjectCatalogAsync();
                await LoadAvailableMcpToolsAsync();
                if (!IsDisposed && HooshvareId == requestedId)
                {
                    _formReady = true;
                }

                return;
            }

            await LoadExistingAsync(requestedId!.Value);
        }
        finally
        {
            _loading = false;
            ApplyPageTitle();
        }
    }

    private void InitializeCreate()
    {
        _editingId = Guid.Empty;
        _editorTabIndex = BasicsTab;
        _capabilityValidationVersion = 0;
        _editIsStatic = false;
        _applyPlatformSeedOnSave = false;
        _editLocalizationResourceName = null;
        _storedDisplayNameKey = null;
        _storedSystemPromptKey = null;
        ClearFieldErrors();
        SetEditFields(
            string.Empty,
            "Custom",
            null,
            HooshvareKind.Assistant,
            "Assistant",
            _activeWorkspaces.FirstOrDefault()?.Id ?? Guid.Empty,
            true,
            false,
            true,
            string.Empty,
            1,
            null,
            new HooshvareRuntimeOptions());
        _editAllowUserModelSelection = false;
        _editAllowComposerEmoji = true;
        _editAllowComposerAudio = false;
        _editAllowComposerAttachment = false;
        _editAllowComposerContext = false;
        _editAgentToolScope = HooshvareAgentToolScopes.Inherit;
        _editAllowedModelConfigurationIds = [];
        _editRagFilterByProjectId = true;
        _editWorkspaceMissing = false;
    }

    private async Task LoadExistingAsync(Guid id)
    {
        HooshvareDefinitionDto? hooshvare = null;
        await ExecuteWithLoadingAsync(async () =>
        {
            hooshvare = await DefinitionAppService.GetAsync(id);
        }, operationKey: "edit", loadingBehavior: LoadingBehavior.None);

        if (IsDisposed || HooshvareId != id)
        {
            return;
        }

        if (hooshvare == null)
        {
            return;
        }

        _editingId = id;
        _editorTabIndex = BasicsTab;
        _capabilityValidationVersion = 0;
        _editIsStatic = hooshvare.IsStatic;
        _applyPlatformSeedOnSave = false;
        _editLocalizationResourceName = hooshvare.LocalizationResourceName;
        _storedDisplayNameKey = HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(hooshvare.DisplayName)
            ? hooshvare.DisplayName
            : null;
        _storedSystemPromptKey = HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(hooshvare.SystemPrompt)
            ? hooshvare.SystemPrompt
            : null;
        ClearFieldErrors();
        SetEditFields(
            hooshvare.ResolvedDisplayName ?? hooshvare.DisplayName,
            hooshvare.SourceModule,
            hooshvare.Description,
            hooshvare.Kind,
            hooshvare.Purpose,
            hooshvare.IsWorkspaceAvailable ? hooshvare.WorkspaceId : Guid.Empty,
            hooshvare.IsEnabled,
            hooshvare.IsPublic,
            hooshvare.PersistChatSession,
            hooshvare.ResolvedSystemPrompt ?? hooshvare.SystemPrompt,
            hooshvare.PromptVersion,
            hooshvare.ShortcutPromptsJson,
            hooshvare.RuntimeOptions);
        _editWorkspaceMissing = !hooshvare.IsWorkspaceAvailable;
        _editAllowUserModelSelection = hooshvare.AllowUserModelSelection;
        _editAgentToolScope = hooshvare.AgentToolScope ?? HooshvareAgentToolScopes.Inherit;
        _editAllowedModelConfigurationIds = hooshvare.AllowedModelConfigurationIds?.Distinct().ToList() ?? [];
        await LoadWorkspaceRoutesAsync(_editWorkspaceId);
        await LoadRagProjectsAsync(id);
        await LoadAvailableMcpToolsAsync();
        if (!IsDisposed && HooshvareId == id)
        {
            _formReady = true;
        }
    }

    protected virtual async Task SaveAsync()
    {
        _formError = null;
        if (!ValidateName() || !ValidateWorkspace())
        {
            _editorTabIndex = BasicsTab;
            if (_editWorkspaceMissing && !IsCreate)
            {
                _formError = L["Hooshvare:WorkspaceMissingSelectNew"];
            }

            return;
        }

        if (IsCreate && !ValidateInstructions())
        {
            _editorTabIndex = InstructionsTab;
            return;
        }

        if (!TryBuildRuntimeOptions(out var runtimeOptions))
        {
            _capabilityValidationVersion++;
            _editorTabIndex = CapabilitiesTab;
            return;
        }

        _saving = true;
        try
        {
            if (IsCreate)
            {
                await CreateAsync(runtimeOptions);
            }
            else
            {
                await UpdateAsync(runtimeOptions);
            }
        }
        finally
        {
            _saving = false;
        }
    }

    protected virtual async Task CreateAsync(HooshvareRuntimeOptions runtimeOptions)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var created = await DefinitionAppService.CreateAsync(new CreateHooshvareDefinitionDto
            {
                SourceModule = string.IsNullOrWhiteSpace(_editSourceModule) ? "Custom" : _editSourceModule.Trim(),
                DisplayName = _editDisplayName.Trim(),
                Description = _editDescription,
                Kind = _editKind,
                Purpose = string.IsNullOrWhiteSpace(_editPurpose) ? "Assistant" : _editPurpose.Trim(),
                WorkspaceId = _editWorkspaceId,
                IsEnabled = _editIsEnabled,
                IsPublic = _editIsPublic,
                PersistChatSession = _editPersistChatSession,
                SystemPrompt = _editSystemPrompt.Trim(),
                ShortcutPromptsJson = _editShortcutPromptsJson,
                RuntimeOptions = runtimeOptions,
                AllowUserModelSelection = _editAllowUserModelSelection,
                AllowedModelConfigurationIds = _editAllowedModelConfigurationIds,
                AgentToolScope = _agentsFeatureEnabled ? _editAgentToolScope : null
            });

            if (IsDisposed)
            {
                return;
            }

            if (_editUseRag)
            {
                await SynchronizeRagProjectBindingsAsync(created.Id, EditBoundRagProjectIds);
            }

            if (IsDisposed)
            {
                return;
            }

            await Notify.SuccessAsync(L["Hooshvare:CreateSuccess"]);
            Navigation.NavigateTo(CatalogRoute);
        }, operationKey: "create", loadingBehavior: LoadingBehavior.None);
    }

    protected virtual async Task UpdateAsync(HooshvareRuntimeOptions runtimeOptions)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            if (_applyPlatformSeedOnSave)
            {
                await DefinitionAppService.RestorePlatformSeedLocalizationAsync(_editingId);
            }

            var displayName = ResolveStoredBusinessText(_storedDisplayNameKey, _editDisplayName);
            var systemPrompt = ResolveStoredBusinessText(_storedSystemPromptKey, _editSystemPrompt);

            await DefinitionAppService.UpdateAsync(_editingId, new UpdateHooshvareDefinitionDto
            {
                DisplayName = displayName,
                Description = _editDescription,
                Kind = _editKind,
                Purpose = _editPurpose,
                LocalizationResourceName = _editLocalizationResourceName,
                WorkspaceId = _editWorkspaceId,
                IsEnabled = _editIsEnabled,
                IsPublic = _editIsPublic,
                PersistChatSession = _editPersistChatSession,
                SystemPrompt = systemPrompt,
                ShortcutPromptsJson = _editShortcutPromptsJson,
                RuntimeOptions = runtimeOptions,
                AllowUserModelSelection = _editAllowUserModelSelection,
                AllowedModelConfigurationIds = _editAllowedModelConfigurationIds,
                AgentToolScope = _agentsFeatureEnabled ? _editAgentToolScope : null
            });

            if (IsDisposed)
            {
                return;
            }

            if (_editUseRag)
            {
                await SynchronizeRagProjectBindingsAsync(_editingId, EditBoundRagProjectIds);
            }

            if (IsDisposed)
            {
                return;
            }

            await Notify.SuccessAsync(L["Hooshvare:Saved"]);
            Navigation.NavigateTo(CatalogRoute);
        }, operationKey: "save", loadingBehavior: LoadingBehavior.None);
    }

    protected virtual string ResolveStoredBusinessText(string? storedKey, string editedValue)
    {
        if (string.IsNullOrWhiteSpace(storedKey))
        {
            return editedValue;
        }

        var resolved = BusinessLocalization.ResolveText(_editLocalizationResourceName, storedKey);
        return string.Equals(editedValue.Trim(), resolved.Trim(), StringComparison.Ordinal)
            ? storedKey
            : editedValue;
    }

    protected virtual string ResolveKind(HooshvareKind kind)
    {
        var key = $"Enum:HooshvareKind:{kind}";
        var localized = L[key];
        return string.Equals(localized, key, StringComparison.Ordinal) ? kind.ToString() : localized;
    }

    private string DisplaySourceModule =>
        string.IsNullOrWhiteSpace(_editSourceModule) ? "Custom" : _editSourceModule;

    /// <summary>Localized name for a stored code (e.g. <c>Hooshvare:SourceModule:SufiCom.Chat</c>), or null when none exists.</summary>
    protected virtual string? ResolveCodeName(string prefix, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var localized = L[$"{prefix}:{code.Trim()}"];
        return localized.ResourceNotFound || string.IsNullOrWhiteSpace(localized.Value) ? null : localized.Value;
    }

    /// <summary>Splits «ارائه‌دهنده: {0} · مدل: {1}» so provider and model can render in LTR spans.</summary>
    private (string Before, string Between, string After) SplitWorkspaceSummaryTemplate()
    {
        var template = L["Hooshvare:WorkspaceSummary"].Value;
        var first = template.IndexOf("{0}", StringComparison.Ordinal);
        var second = template.IndexOf("{1}", StringComparison.Ordinal);
        if (first < 0 || second < first)
        {
            return (string.Empty, " / ", string.Empty);
        }

        return (template[..first], template[(first + 3)..second], template[(second + 3)..]);
    }

    protected virtual string ResolveCreateKindHelp(HooshvareKind kind)
    {
        var key = $"Hooshvare:CreateKindHelp:{kind}";
        var localized = L[key];
        return string.Equals(localized, key, StringComparison.Ordinal)
            ? L["Hooshvare:CreateKindHelp"]
            : localized;
    }

    protected virtual bool ValidateName()
    {
        _nameError = null;
        if (string.IsNullOrWhiteSpace(_editDisplayName))
        {
            _nameError = L["Hooshvare:CreateNameRequired"];
            return false;
        }

        if (_editDisplayName.Trim().Length > HooshvareConsts.MaxDisplayNameLength)
        {
            _nameError = L["Hooshvare:CreateNameTooLong", HooshvareConsts.MaxDisplayNameLength];
            return false;
        }

        return true;
    }

    protected virtual bool ValidateWorkspace()
    {
        _workspaceError = null;
        var choices = IsCreate ? _activeWorkspaces : _workspaces;
        var valid = _editWorkspaceId != Guid.Empty && choices.Any(workspace => workspace.Id == _editWorkspaceId);
        _editWorkspaceMissing = !valid;
        if (!valid && IsCreate)
        {
            _workspaceError = L["Hooshvare:CreateWorkspaceRequired"];
        }

        return valid;
    }

    protected virtual bool ValidateInstructions()
    {
        _instructionsError = null;
        if (string.IsNullOrWhiteSpace(_editSystemPrompt))
        {
            _instructionsError = L["Hooshvare:CreateInstructionsRequired"];
        }
        else if (_editSystemPrompt.Trim().Length > HooshvareConsts.MaxSystemPromptLength)
        {
            _instructionsError = L[
                "Hooshvare:CreateInstructionsTooLong",
                HooshvareConsts.MaxSystemPromptLength];
        }

        return string.IsNullOrWhiteSpace(_instructionsError);
    }

    protected virtual void ClearFieldErrors()
    {
        _nameError = null;
        _workspaceError = null;
        _instructionsError = null;
    }

    protected virtual async Task OnWorkspaceSelectedAsync(Guid workspaceId)
    {
        _editWorkspaceId = workspaceId;
        _workspaceError = null;
        var choices = IsCreate ? _activeWorkspaces : _workspaces;
        _editWorkspaceMissing = workspaceId == Guid.Empty
            || !choices.Any(workspace => workspace.Id == workspaceId);
        await LoadWorkspaceRoutesAsync(workspaceId);
    }

    protected virtual Task OnSystemPromptChangedAsync(string? instructions)
    {
        _editSystemPrompt = instructions ?? string.Empty;
        _instructionsError = null;
        return Task.CompletedTask;
    }

    protected virtual void SetEditFields(
        string displayName,
        string sourceModule,
        string? description,
        HooshvareKind kind,
        string purpose,
        Guid workspaceId,
        bool isEnabled,
        bool isPublic,
        bool persistChatSession,
        string systemPrompt,
        int promptVersion,
        string? shortcutPromptsJson,
        HooshvareRuntimeOptions runtimeOptions)
    {
        _editDisplayName = displayName;
        _editSourceModule = sourceModule;
        _editDescription = description;
        _editKind = kind;
        _editPurpose = purpose;
        _editWorkspaceId = workspaceId;
        _editIsEnabled = isEnabled;
        _editIsPublic = isPublic;
        _editPersistChatSession = persistChatSession;
        _editSystemPrompt = systemPrompt;
        _editPromptVersion = promptVersion;
        _editShortcutPromptsJson = shortcutPromptsJson;
        SetRuntimeOptionFields(runtimeOptions);
    }

    private WorkspaceDto? _selectedWorkspace =>
        _workspaces.FirstOrDefault(item => item.Id == _editWorkspaceId);

    private IReadOnlyList<WorkspaceDto> _activeWorkspaces =>
        _workspaces.Where(item => item.IsActive).ToList();

    private IReadOnlyList<WorkspaceDto> WorkspaceChoices =>
        IsCreate ? _activeWorkspaces : _workspaces;

    protected virtual void SetRuntimeOptionFields(HooshvareRuntimeOptions runtimeOptions)
    {
        _storedRuntimeOptions = runtimeOptions ?? new HooshvareRuntimeOptions();
        SetTemperature(_storedRuntimeOptions.Temperature);
        _webLimitsUnparseable = false;
        _webOptions = new()
        {
            UseWebSearch = _storedRuntimeOptions.UseWebSearch,
            WebSearchMaxResults = _storedRuntimeOptions.WebSearchMaxResults,
            WebSearchMaxPagesToFetch = _storedRuntimeOptions.WebSearchMaxPagesToFetch
        };
        _editUseRag = _storedRuntimeOptions.UseRag;
        _editRagTopKText = HooshvareRagRuntimeOptionsFields.FormatOptional(_storedRuntimeOptions.RagTopK);
        _editRagMinSimilarityText = HooshvareRagRuntimeOptionsFields.FormatOptional(_storedRuntimeOptions.RagMinSimilarity);
        _editRagArticleExpandMinSimilarityText = HooshvareRagRuntimeOptionsFields.FormatOptional(
            _storedRuntimeOptions.RagArticleExpandMinSimilarity);
        _editRagArticleExpandMaxResultsText = HooshvareRagRuntimeOptionsFields.FormatOptional(
            _storedRuntimeOptions.RagArticleExpandMaxResults);
        _editRagSourceName = HooshvareRagSourceNames.Normalize(_storedRuntimeOptions.RagSourceName);
        _editRagFilterByProjectId = _storedRuntimeOptions.RagFilterByProjectId;
        _editRagMetadataFiltersJson = HooshvareRagRuntimeOptionsDefaults.FormatMetadataFiltersJson(
            _storedRuntimeOptions.RagMetadataFilters);
        _editUseMcpTools = _storedRuntimeOptions.UseMcpTools;
        _editAllowedMcpToolNames = (_storedRuntimeOptions.AllowedMcpToolNames ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        _editAllowComposerEmoji = _storedRuntimeOptions.AllowComposerEmoji;
        _editAllowComposerAudio = _storedRuntimeOptions.AllowComposerAudio;
        _editAllowComposerAttachment = _storedRuntimeOptions.AllowComposerAttachment;
        _editAllowComposerContext = _storedRuntimeOptions.AllowComposerContext;
        _editRagProjectIds = [];
        _availableRagProjects = [];
    }

    protected virtual void ApplyEffectiveRuntimePolicy(HooshvareEffectiveConfigurationDto effective)
    {
        _webLimitsUnparseable = false;
        _webOptions = new()
        {
            UseWebSearch = effective.UseWebSearch,
            WebSearchMaxResults = effective.WebSearchMaxResults,
            WebSearchMaxPagesToFetch = effective.WebSearchMaxPagesToFetch
        };
        _editUseRag = effective.UseRag;
        _editRagTopKText = HooshvareRagRuntimeOptionsFields.FormatOptional(effective.RagTopK);
        _editRagMinSimilarityText = HooshvareRagRuntimeOptionsFields.FormatOptional(effective.RagMinSimilarity);
        _editRagArticleExpandMinSimilarityText = HooshvareRagRuntimeOptionsFields.FormatOptional(
            effective.RagArticleExpandMinSimilarity);
        _editRagArticleExpandMaxResultsText = HooshvareRagRuntimeOptionsFields.FormatOptional(
            effective.RagArticleExpandMaxResults);
        _editRagSourceName = HooshvareRagSourceNames.Normalize(effective.RagSourceName);
        _editRagFilterByProjectId = effective.RagFilterByProjectId;
        _editRagMetadataFiltersJson = HooshvareRagRuntimeOptionsDefaults.FormatMetadataFiltersJson(
            effective.RagMetadataFilters);
        SetTemperature(effective.Temperature);
        _editUseMcpTools = effective.UseMcpTools;
        _editAllowedMcpToolNames = (effective.AllowedMcpToolNames ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        _editAllowComposerEmoji = effective.AllowComposerEmoji;
        _editAllowComposerAudio = effective.AllowComposerAudio;
        _editAllowComposerAttachment = effective.AllowComposerAttachment;
        _editAllowComposerContext = effective.AllowComposerContext;
        if (effective.WorkspaceId != Guid.Empty)
        {
            _editWorkspaceId = effective.WorkspaceId;
        }
    }

    protected virtual bool TryBuildRuntimeOptions(out HooshvareRuntimeOptions options)
    {
        options = new HooshvareRuntimeOptions();
        if (_temperatureInvalid || _webLimitsUnparseable || !HooshvareWebResearchFields.HasValidLimits(_webOptions))
        {
            // The inline error under the field explains it; no form-level message.
            return false;
        }

        if (_editTemperature is < 0f or > 2f
            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalInt(_editRagTopKText, out var ragTopK)
            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalFloat(_editRagMinSimilarityText, out var ragMinSimilarity)
            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalFloat(
                _editRagArticleExpandMinSimilarityText,
                out var expandMinSimilarity)
            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalInt(
                _editRagArticleExpandMaxResultsText,
                out var expandMaxResults)
            || ragTopK is < 1 or > 100
            || ragMinSimilarity is < 0 or > 1
            || expandMinSimilarity is < 0 or > 1
            || expandMaxResults is < 1 or > 50)
        {
            _formError = L["Hooshvare:RagNumericInvalid"];
            return false;
        }

        if (!HooshvareRagRuntimeOptionsFields.TryParseMetadataFilters(
                _editRagMetadataFiltersJson,
                out var metadataFilters))
        {
            _formError = L["Hooshvare:RagMetadataFiltersInvalid"];
            return false;
        }

        var allowedToolNames = _editAllowedMcpToolNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        options = new HooshvareRuntimeOptions
        {
            Temperature = _editTemperature,
            UseWebSearch = _webOptions.UseWebSearch,
            WebSearchMaxResults = _webOptions.WebSearchMaxResults,
            WebSearchMaxPagesToFetch = _webOptions.WebSearchMaxPagesToFetch,
            UseRag = _editUseRag,
            RagTopK = ragTopK,
            RagMinSimilarity = ragMinSimilarity,
            RagArticleExpandMinSimilarity = expandMinSimilarity,
            RagArticleExpandMaxResults = expandMaxResults,
            UseMcpTools = _editUseMcpTools,
            AllowedMcpToolNames = allowedToolNames,
            RagSourceName = HooshvareRagSourceNames.Normalize(_editRagSourceName),
            RagMetadataFilters = metadataFilters,
            RagFilterByProjectId = _editRagFilterByProjectId && !IsEditHooshvareKnowledgeSource,
            AllowComposerEmoji = _editAllowComposerEmoji,
            AllowComposerAudio = _editAllowComposerAudio,
            AllowComposerAttachment = _editAllowComposerAttachment,
            AllowComposerContext = _editAllowComposerContext
        };

        return true;
    }

    protected virtual async Task LoadRagProjectCatalogAsync()
    {
        if (IsDisposed)
        {
            return;
        }

        _availableRagProjects = [];
        _editRagProjectIds = [];
        try
        {
            _availableRagProjects = await DefinitionAppService.GetAvailableRagProjectsAsync() ?? [];
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch
        {
            _availableRagProjects = [];
        }
    }

    protected virtual async Task LoadRagProjectsAsync(Guid hooshvareId)
    {
        if (IsDisposed)
        {
            return;
        }

        _availableRagProjects = [];
        _editRagProjectIds = [];
        try
        {
            var definition = await PlaygroundAppService.GetDefinitionAsync(hooshvareId);
            _ragProjectsLoadError = definition.RagProjectsLoadError;
            _availableRagProjects = definition.AvailableRagProjects ?? [];
            _editRagProjectIds = definition.EffectiveConfiguration.RagProjectIds?.Distinct().ToList() ?? [];
            AddUnknownRagProjectChips();
            ApplyEffectiveRuntimePolicy(definition.EffectiveConfiguration);
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch
        {
            if (IsDisposed)
            {
                return;
            }

            var bindings = await RagProjectBindingAppService.GetListAsync(
                hooshvareId,
                new GetHooshvareRagProjectBindingsInput { IncludeDisabled = false });
            _ragProjectsLoadError ??= L["Hooshvare:RagProjectsUnavailable"];
            _editRagProjectIds = bindings.Select(binding => binding.ProjectId).Distinct().ToList();
            AddUnknownRagProjectChips();
        }
    }

    private void AddUnknownRagProjectChips()
    {
        foreach (var projectId in _editRagProjectIds)
        {
            if (_availableRagProjects.Any(project => project.Id == projectId))
            {
                continue;
            }

            _availableRagProjects.Add(new HooshvarePlaygroundRagProjectDto
            {
                Id = projectId,
                Name = L["Hooshvare:UnknownRagProject", projectId.ToString("D")],
                Slug = projectId.ToString("N")[..8],
                IsRagReady = false
            });
        }
    }

    protected virtual async Task SynchronizeRagProjectBindingsAsync(Guid hooshvareId, IReadOnlyList<Guid> projectIds)
    {
        var desired = projectIds.Where(id => id != Guid.Empty).Distinct().ToHashSet();
        var existing = await RagProjectBindingAppService.GetListAsync(
            hooshvareId,
            new GetHooshvareRagProjectBindingsInput { IncludeDisabled = true });

        if (!string.IsNullOrWhiteSpace(_ragProjectsLoadError))
        {
            foreach (var binding in existing)
            {
                desired.Add(binding.ProjectId);
            }
        }

        foreach (var binding in existing)
        {
            if (desired.Contains(binding.ProjectId))
            {
                if (!binding.IsEnabled)
                {
                    await RagProjectBindingAppService.SetAsync(
                        hooshvareId,
                        binding.ProjectId,
                        new SetHooshvareRagProjectBindingInput { Enabled = true },
                        binding.SourceName);
                }
            }
            else
            {
                await RagProjectBindingAppService.RemoveAsync(hooshvareId, binding.ProjectId, binding.SourceName);
            }
        }

        var existingIds = existing.Select(binding => binding.ProjectId).ToHashSet();
        foreach (var projectId in desired.Except(existingIds))
        {
            var sourceName = _availableRagProjects.FirstOrDefault(project => project.Id == projectId)?.SourceName
                ?? HooshvareRagSourceNames.HelpDeskKnowledgeBase;
            await RagProjectBindingAppService.SetAsync(
                hooshvareId,
                projectId,
                new SetHooshvareRagProjectBindingInput { Enabled = true },
                sourceName);
        }
    }

    protected virtual Task OnRagProjectsChangedAsync(IReadOnlyList<Guid> values)
    {
        _editRagProjectIds = values?.Distinct().ToList() ?? [];
        return Task.CompletedTask;
    }

    protected bool IsEditHooshvareKnowledgeSource =>
        HooshvareRagSourceNames.IsHooshvareKnowledgeBase(_editRagSourceName);

    protected IReadOnlyList<Guid> EditBoundRagProjectIds =>
        IsEditHooshvareKnowledgeSource ? [] : _editRagProjectIds;

    protected virtual Task OnRagSourceNameChangedAsync(string? value)
    {
        _editRagSourceName = HooshvareRagSourceNames.Normalize(value);
        return Task.CompletedTask;
    }

    protected virtual async Task LoadAvailableMcpToolsAsync()
    {
        if (IsDisposed)
        {
            return;
        }

        _availableMcpTools = [];
        _mcpToolsLoadFailed = false;
        try
        {
            _availableMcpTools = await DefinitionAppService.GetAvailableMcpToolsAsync() ?? [];
            PruneAssistantWriteTools();
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (AbpAuthorizationException)
        {
            _mcpToolsLoadFailed = true;
        }
        catch
        {
            _mcpToolsLoadFailed = true;
        }
    }

    protected virtual Task OnAllowedMcpToolsChangedAsync(IReadOnlyList<string> values)
    {
        _editAllowedMcpToolNames = values?
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];
        return Task.CompletedTask;
    }

    protected virtual Task OnEditKindChangedAsync(HooshvareKind kind)
    {
        _editKind = kind;
        PruneAssistantWriteTools();
        return Task.CompletedTask;
    }

    protected virtual async Task ConfirmResetToDefaultAsync()
    {
        if (!_editIsStatic || _editingId == Guid.Empty || IsDisposed)
        {
            return;
        }

        var confirmed = await Message.ConfirmAsync(
            L["Hooshvare:ResetToDefaultBody"],
            L["Hooshvare:ResetToDefaultTitle"],
            options =>
            {
                options.ConfirmButtonText = L["Hooshvare:ResetToDefaultConfirm"];
                options.CancelButtonText = L["Hooshvare:Leave"];
                options.CloseOnBackdropClick = true;
            });
        if (!confirmed || IsDisposed)
        {
            return;
        }

        // A failed seed lookup must surface as an error message, not kill the circuit (sufi-chain#340).
        await ExecuteWithLoadingAsync(async () =>
        {
            await ApplyPlatformSeedAsync();
            _defaultsLoaded = _applyPlatformSeedOnSave;
        }, operationKey: "reset-defaults", loadingBehavior: LoadingBehavior.None);
    }

    protected virtual async Task ApplyPlatformSeedAsync()
    {
        if (!_editIsStatic || _editingId == Guid.Empty || IsDisposed)
        {
            return;
        }

        var seed = await DefinitionAppService.GetPlatformSeedAsync(_editingId);
        if (IsDisposed)
        {
            return;
        }

        var ragProjectIds = _editRagProjectIds;
        var ragCatalog = _availableRagProjects;
        _editDisplayName = seed.DisplayName ?? string.Empty;
        _editSystemPrompt = seed.SystemPrompt ?? string.Empty;
        _editShortcutPromptsJson = seed.ShortcutPromptsJson;
        _editIsPublic = seed.IsPublic;
        _editPersistChatSession = seed.PersistChatSession;
        _editAllowUserModelSelection = seed.AllowUserModelSelection;
        _editAllowedModelConfigurationIds = seed.AllowedModelConfigurationIds?.Distinct().ToList() ?? [];
        SetRuntimeOptionFields(seed.RuntimeOptions ?? new HooshvareRuntimeOptions());
        _editRagProjectIds = ragProjectIds;
        _availableRagProjects = ragCatalog;
        _applyPlatformSeedOnSave = true;
        PruneAssistantWriteTools();
    }

    protected virtual void PruneAssistantWriteTools()
    {
        if (_editKind != HooshvareKind.Assistant)
        {
            return;
        }

        var readOnlyNames = _availableMcpTools
            .Where(tool => tool.ReadOnly && !string.IsNullOrWhiteSpace(tool.Name))
            .Select(tool => tool.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _editAllowedMcpToolNames = _editAllowedMcpToolNames
            .Where(readOnlyNames.Contains)
            .ToList();
    }

    private IReadOnlyList<HooshvarePlaygroundMcpToolDto> McpToolChoices
    {
        get
        {
            var assistant = _editKind == HooshvareKind.Assistant;
            var byName = new Dictionary<string, HooshvarePlaygroundMcpToolDto>(StringComparer.OrdinalIgnoreCase);
            foreach (var tool in _availableMcpTools)
            {
                if (string.IsNullOrWhiteSpace(tool.Name) || byName.ContainsKey(tool.Name))
                {
                    continue;
                }

                if (assistant && !tool.ReadOnly)
                {
                    continue;
                }

                byName[tool.Name] = tool;
            }

            foreach (var name in _editAllowedMcpToolNames)
            {
                if (string.IsNullOrWhiteSpace(name) || byName.ContainsKey(name))
                {
                    continue;
                }

                if (assistant)
                {
                    continue;
                }

                byName[name] = new HooshvarePlaygroundMcpToolDto { Name = name };
            }

            return byName.Values
                .OrderBy(tool => tool.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }

    protected virtual Task OnShortcutPromptsChangedAsync(string? value)
    {
        _editShortcutPromptsJson = value;
        return Task.CompletedTask;
    }

    protected virtual Task OnAllowedModelRoutesChangedAsync(IReadOnlyList<Guid> values)
    {
        _editAllowedModelConfigurationIds = values?.Where(id => id != Guid.Empty).Distinct().ToList() ?? [];
        return Task.CompletedTask;
    }

    private IReadOnlyList<AIModelConfigurationDto> ChatRoutes =>
        _workspaceModelConfigurations
            .Where(route => route.CapabilityType == AICapabilityType.ChatCompletion && route.IsEnabled)
            .OrderBy(route => route.Priority)
            .ThenBy(route => route.ModelId, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private IReadOnlyList<AIModelConfigurationDto> SelectableChatRoutes =>
        ChatRoutes.Where(route => route.IsUserSelectable).ToList();

    private IReadOnlyList<AIModelConfigurationDto> AllowlistRouteChoices
    {
        get
        {
            var byId = ChatRoutes.ToDictionary(route => route.Id);
            return SelectableChatRoutes.Select(route => route.Id)
                .Concat(_editAllowedModelConfigurationIds)
                .Where(id => byId.ContainsKey(id))
                .Distinct()
                .Select(id => byId[id])
                .ToList();
        }
    }

    private bool ShowsMcpResponsesWarning =>
        _editUseMcpTools && ChatRoutes.Any(route => route.OpenAIApiMode == OpenAIApiMode.Responses);

    private async Task LoadWorkspaceRoutesAsync(Guid workspaceId)
    {
        _workspaceModelConfigurations = [];
        _workspaceRoutesLoadFailed = false;
        if (IsDisposed || workspaceId == Guid.Empty)
        {
            return;
        }

        if (_workspaces.Count > 0 && _workspaces.All(workspace => workspace.Id != workspaceId))
        {
            return;
        }

        try
        {
            _workspaceModelConfigurations = await AIAppService.GetModelConfigurationsAsync(workspaceId);
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (AbpAuthorizationException)
        {
            _workspaceRoutesLoadFailed = true;
        }
        catch (Volo.Abp.BusinessException)
        {
            _workspaceRoutesLoadFailed = true;
        }
    }

    private string FormatWorkspaceLabel(WorkspaceDto workspace)
    {
        var label = $"{workspace.Name} ({workspace.Provider} / {workspace.Model})";
        return workspace.IsInherited ? $"{label} · {L["Hooshvare:InheritedWorkspace"]}" : label;
    }

    private string FormatModelRouteLabel(AIModelConfigurationDto route)
    {
        var name = string.IsNullOrWhiteSpace(route.DisplayName) ? route.ModelId : route.DisplayName;
        var mode = route.OpenAIApiMode == OpenAIApiMode.Responses
            ? L["Hooshvare:ApiModeResponses"]
            : L["Hooshvare:ApiModeChatCompletions"];
        var selectable = route.IsUserSelectable
            ? L["Hooshvare:RouteSelectable"]
            : L["Hooshvare:RouteNotSelectable"];
        var flags = new List<string>();
        if (route.AcceptsImageInput == true)
        {
            flags.Add(L["AcceptsImageInput"]);
        }

        if (route.AcceptsFileInput == true)
        {
            flags.Add(L["AcceptsFileInput"]);
        }

        if (route.SupportsReasoning == true)
        {
            flags.Add(L["SupportsReasoning"]);
        }

        var flagText = flags.Count == 0 ? string.Empty : " · " + string.Join(" · ", flags);
        return $"{name} · {mode} · {selectable}{flagText}";
    }

    private string FormatRagProjectLabel(HooshvarePlaygroundRagProjectDto project)
    {
        var status = project.IsRagReady
            ? L["Hooshvare:RagProjectReady"]
            : L["Hooshvare:RagProjectNotReadyStatus"];
        return $"{project.Name} ({project.Slug}) · {status}";
    }

    private static string FormatMcpToolLabel(HooshvarePlaygroundMcpToolDto tool)
    {
        if (string.IsNullOrWhiteSpace(tool.Source))
        {
            return tool.Name;
        }

        return $"{tool.Name} ({tool.Source})";
    }

    private EntityBreadcrumbTracker? _entityBreadcrumb;

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        (_entityBreadcrumb ??= new EntityBreadcrumbTracker(PageLayout, a => InvokeAsync(a))).Set(IsCreate ? null : _editDisplayName);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _entityBreadcrumb?.Dispose();
            _entityBreadcrumb = null;
        }

        base.Dispose(disposing);
    }
}
