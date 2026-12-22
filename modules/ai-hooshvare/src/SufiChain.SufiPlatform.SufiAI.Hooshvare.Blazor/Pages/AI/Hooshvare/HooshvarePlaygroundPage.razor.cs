using System.Text.Json;

using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

using SufiChain.SufiPlatform.UI.Layout;

using SufiChain.SufiBlazor.Components;

using SufiChain.SufiBlazor.Components.Feedback;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using Volo.Abp.Timing;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiCom;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Pages.AI.Hooshvare;



public partial class HooshvarePlaygroundPage : AIHooshvareComponentBase

{

    private const string InspectorKeyModelPolicy = "model-policy";

    private const string InspectorKeyRequestContext = "request-context";

    private const string InspectorKeyDraft = "draft";

    private const string InspectorKeyDiagnostics = "diagnostics";

    private const string InspectorKeyProposals = "proposals";



    [Parameter]

    public Guid HooshvareId { get; set; }



    [Inject]

    protected IPageLayout PageLayout { get; set; } = default!;



    [Inject]

    protected NavigationManager Navigation { get; set; } = default!;



    private IHooshvarePlaygroundAppService? _playgroundAppService;

    private HooshvarePlaygroundDefinitionDto? _definition;

    private HooshvarePlaygroundSessionDetailDto? _detail;

    private IReadOnlyList<HooshvarePlaygroundSessionDto> _sessions = Array.Empty<HooshvarePlaygroundSessionDto>();

    private IReadOnlyList<ChatTimelineMessage> _timeline = Array.Empty<ChatTimelineMessage>();

    private bool _loading;

    private string? _loadError;

    private bool _loadingSession;

    private bool _creatingSession;

    private bool _savingDraft;

    private bool _sending;

    private bool _generatingProposal;

    private bool _removingOverride;

    private bool _draftDirty;

    private bool _canEdit;

    private bool _canViewRuns;

    private bool _canManagePrompts;

    private bool _sessionsPinned = true;

    private bool _inspectorPinned = true;

    private string _inspectorItemKey = InspectorKeyRequestContext;

    private string _composerText = string.Empty;

    private string _draftSystemPrompt = string.Empty;

    private Guid _draftWorkspaceId;

    private float? _draftTemperature;

    protected float DraftTemperature
    {
        get => _draftTemperature ?? 0.7f;
        set
        {
            _draftTemperature = value;
            MarkDraftDirty();
        }
    }

    private bool _draftUseMcp;

    private IReadOnlyList<string> _draftAllowedMcpToolNames = Array.Empty<string>();

    private HooshvareRuntimeOptions _webOptions = new();

    private Task WebOptionsChanged() { MarkDraftDirty(); return Task.CompletedTask; }

    private bool _draftUseRag;

    private bool _draftAllowComposerEmoji = true;

    private bool _draftAllowComposerAudio;

    private bool _draftAllowComposerAttachment;

    private bool _draftAllowComposerContext;

    private string? _draftRagTopK;

    private string? _draftRagMinSimilarity;

    private string? _draftRagArticleExpandMinSimilarity;

    private string? _draftRagArticleExpandMaxResults;

    private string? _draftRagSourceName;

    private bool _draftRagFilterByProjectId;

    private string? _draftRagMetadataFiltersJson;

    private IReadOnlyList<Guid> _draftRagProjectIds = Array.Empty<Guid>();

    private Guid _previewRagProjectId;

    private HooshvareContextUsageDto? _playgroundContextUsage;

    private Guid? _modelConfigurationId;
    private string? _reasoningEffort;
    private AIModelRouteDto? _selectedRoute;

    private Dictionary<string, string> _requestContextValues = new(StringComparer.OrdinalIgnoreCase);

    private bool _contextValidationAttempted;

    private readonly Dictionary<string, List<HooshvarePlaygroundCatalogItemDto>> _contextCatalogs = new(StringComparer.OrdinalIgnoreCase);

    private IReadOnlyList<HooshvareContextTurnDto> _turns = Array.Empty<HooshvareContextTurnDto>();



    protected ChatComposerCapabilitiesDto PlaygroundComposerCapabilities =>

        new()

        {

            CanUseRichComposer = _draftAllowComposerEmoji || _draftAllowComposerAudio || _draftAllowComposerAttachment,

            CanAttachFiles = _draftAllowComposerAttachment,

            CanRecordVoice = _draftAllowComposerAudio,

            CanShareLocation = false,

            CanPickFromGallery = false,

            CanUseOperatorHooshvare = false,

            MaxFilesPerMessage = _draftAllowComposerAttachment ? 10 : 0,

            MaxVoiceRecordingSeconds = _draftAllowComposerAudio ? 120 : 0,

            AllowedFileTypes = _draftAllowComposerAttachment

                ? ChatAttachmentAllowedFileTypes.All

                : ChatAttachmentAllowedFileTypes.None

        };



    protected IHooshvarePlaygroundAppService PlaygroundAppService =>

        LazyGetRequiredService(ref _playgroundAppService);



    private IHooshvareContextUsageAppService? _contextUsageAppService;



    protected IHooshvareContextUsageAppService ContextUsageAppService =>

        LazyGetRequiredService(ref _contextUsageAppService);



    protected override async Task OnInitializedAsync()

    {

        PageLayout.Title = L["Hooshvare:Playground"];

        try

        {

            _canEdit = await IsGrantedAsync(AIHooshvarePermissions.Edit);

            _canViewRuns = await IsGrantedAsync(AIHooshvarePermissions.ViewRuns);

            _canManagePrompts = await IsGrantedAsync(AIHooshvarePermissions.ManagePrompts);

            await LoadAsync();

        }

        catch (Exception ex)

        {

            HandleLoadException(ex);

        }

    }



    protected virtual async Task LoadAsync()

    {

        _loadError = null;

        _loading = true;

        try

        {

            _definition = await PlaygroundAppService.GetDefinitionAsync(HooshvareId);

            PageLayout.Title = L["Hooshvare:PlaygroundTitle", _definition.DisplayName];

            InitializeRequestContext();

            await ApplyStaticContextDefaultsAsync();

            await LoadAllContextCatalogsAsync();

            _sessions = await PlaygroundAppService.GetListAsync(new GetHooshvarePlaygroundSessionsInput

            {

                HooshvareId = HooshvareId,

                MaxResultCount = 50

            });



            var selectedSessionId = _detail?.Session.Id;

            if (selectedSessionId.HasValue && _sessions.Any(item => item.Id == selectedSessionId.Value))

            {

                await SelectSessionAsync(selectedSessionId.Value);

            }

            else if (_sessions.Count > 0)

            {

                await SelectSessionAsync(_sessions[0].Id);

            }

            else

            {

                _detail = null;

                _timeline = Array.Empty<ChatTimelineMessage>();

                _turns = Array.Empty<HooshvareContextTurnDto>();

            }

        }

        catch (Exception ex)

        {

            HandleLoadException(ex);

        }

        finally

        {

            _loading = false;

        }

    }

    protected virtual void HandleLoadException(Exception exception)

    {

        Logger.LogError(exception, "Failed to load Hooshvare playground {HooshvareId}", HooshvareId);

        _loadError = L[HooshvarePlaygroundLoadErrorResolver.ResolveKey(exception)];

    }



    protected virtual async Task CreateSessionAsync()

    {

        _creatingSession = true;

        try

        {

            var session = await PlaygroundAppService.CreateSessionAsync(new CreateHooshvarePlaygroundSessionInput

            {

                HooshvareId = HooshvareId

            });

            _sessions = await PlaygroundAppService.GetListAsync(new GetHooshvarePlaygroundSessionsInput

            {

                HooshvareId = HooshvareId,

                MaxResultCount = 50

            });

            await SelectSessionAsync(session.Id);

        }

        finally

        {

            _creatingSession = false;

        }

    }



    protected virtual async Task SelectSessionAsync(Guid sessionId)

    {

        _loadingSession = true;

        try

        {

            _detail = await PlaygroundAppService.GetSessionAsync(sessionId);

            SetDraft(_detail.Draft);

            MapTimeline();

            await LoadTurnsAsync(sessionId);

            await LoadPlaygroundContextUsageAsync(sessionId);

            await ApplyPlaygroundSessionContextAsync();

            await ApplyStaticContextDefaultsAsync();

        }

        finally

        {

            _loadingSession = false;

        }

    }



    protected virtual async Task SaveDraftAsync()

    {

        if (_detail == null || (!_canEdit && !_canManagePrompts))

        {

            return;

        }



        if (!TryBuildDraftConfiguration(out var draftInput))

        {

            return;

        }



        _savingDraft = true;

        try

        {

            var draft = await PlaygroundAppService.UpdateDraftAsync(

                _detail.Session.Id,

                draftInput);

            _detail.Draft = draft;

            SetDraft(draft);

            await Message.SuccessAsync(L["Hooshvare:DraftSaved"]);

        }

        finally

        {

            _savingDraft = false;

        }

    }



    protected virtual bool TryBuildDraftConfiguration(out UpdateHooshvarePlaygroundDraftInput input)

    {

        input = new UpdateHooshvarePlaygroundDraftInput();

        if (!HooshvareRagRuntimeOptionsFields.TryParseOptionalInt(_draftRagTopK, out var ragTopK)

            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalFloat(_draftRagMinSimilarity, out var ragMinSimilarity)

            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalFloat(

                _draftRagArticleExpandMinSimilarity,

                out var expandMinSimilarity)

            || !HooshvareRagRuntimeOptionsFields.TryParseOptionalInt(

                _draftRagArticleExpandMaxResults,

                out var expandMaxResults)

            || ragTopK is < 1 or > 100

            || ragMinSimilarity is < 0 or > 1

            || expandMinSimilarity is < 0 or > 1

            || expandMaxResults is < 1 or > 50)

        {

            _ = Message.ErrorAsync(L["Hooshvare:RagNumericInvalid"]);

            return false;

        }



        if (!HooshvareRagRuntimeOptionsFields.TryParseMetadataFilters(

                _draftRagMetadataFiltersJson,

                out var metadataFilters))

        {

            _ = Message.ErrorAsync(L["Hooshvare:RagMetadataFiltersInvalid"]);

            return false;

        }



        input = new UpdateHooshvarePlaygroundDraftInput

        {

            SystemPrompt = _draftSystemPrompt,

            WorkspaceId = _draftWorkspaceId,

            Temperature = _draftTemperature,

            UseMcpTools = _draftUseMcp,

            AllowedMcpToolNames = _draftAllowedMcpToolNames.ToList(),

            UseWebSearch = _webOptions.UseWebSearch,

            WebSearchMaxResults = _webOptions.WebSearchMaxResults,

            WebSearchMaxPagesToFetch = _webOptions.WebSearchMaxPagesToFetch,

            UseRag = _draftUseRag,

            RagTopK = ragTopK,

            RagMinSimilarity = ragMinSimilarity,

            RagArticleExpandMinSimilarity = expandMinSimilarity,

            RagArticleExpandMaxResults = expandMaxResults,

            RagSourceName = HooshvareRagSourceNames.Normalize(_draftRagSourceName),

            RagFilterByProjectId = _draftRagFilterByProjectId && !IsDraftHooshvareKnowledgeSource,

            RagMetadataFilters = metadataFilters,

            RagProjectIds = _draftRagProjectIds.ToList(),

            AllowComposerEmoji = _draftAllowComposerEmoji,

            AllowComposerAudio = _draftAllowComposerAudio,

            AllowComposerAttachment = _draftAllowComposerAttachment,

            AllowComposerContext = _draftAllowComposerContext

        };



        return true;

    }



    protected virtual async Task SendPreviewAsync(ChatComposerSendRequest request)

    {

        if (_detail == null || string.IsNullOrWhiteSpace(request.Body))

        {

            return;

        }



        if (_draftDirty && (_canEdit || _canManagePrompts))

        {

            await SaveDraftAsync();

        }



        await ApplyPlaygroundSessionContextAsync();

        var messageBody = request.Body.Trim();

        if (!await TryAcceptPreviewContextAsync(messageBody))

        {

            return;

        }



        _contextValidationAttempted = false;

        _composerText = string.Empty;

        AppendOptimisticUserMessage(messageBody);

        _sending = true;

        try

        {

            await PlaygroundAppService.SendPreviewAsync(

                _detail.Session.Id,

                new HooshvarePlaygroundPreviewInput

                {

                    Message = messageBody,

                    MetadataJson = BuildRequestContextMetadataJson(),

                    ModelConfigurationId = _modelConfigurationId,
                    ReasoningEffort = _reasoningEffort

                });

            _detail = await PlaygroundAppService.GetSessionAsync(_detail.Session.Id);

            SetDraft(_detail.Draft);

            MapTimeline();

            await LoadTurnsAsync(_detail.Session.Id);

            await LoadPlaygroundContextUsageAsync(_detail.Session.Id);

            _sessions = await PlaygroundAppService.GetListAsync(new GetHooshvarePlaygroundSessionsInput

            {

                HooshvareId = HooshvareId,

                MaxResultCount = 50

            });

        }

        catch (Exception exception)

        {

            if (!IsDisposed)

            {

                try

                {

                    await ReloadCurrentSessionAsync();

                }

                catch (Volo.Abp.Authorization.AbpAuthorizationException)

                {

                    _detail = null;

                    _timeline = Array.Empty<ChatTimelineMessage>();

                }

                catch (ObjectDisposedException)

                {

                }

                catch

                {

                }



                if (!IsDisposed)

                {

                    Logger.LogException(exception);

                    AppendAssistantNotice(L["Hooshvare:PlaygroundReplyFailed"]);

                }

            }

        }

        finally

        {

            _sending = false;

        }

    }



    protected virtual async Task GenerateProposalAsync()

    {

        if (_detail == null || !_canManagePrompts)

        {

            return;

        }



        _generatingProposal = true;

        try

        {

            await PlaygroundAppService.GenerateProposalAsync(

                _detail.Session.Id,

                new GenerateHooshvareImprovementProposalInput

                {

                    MessageIds = _detail.Messages.Select(item => item.Id).ToList()

                });

            await ReloadCurrentSessionAsync();

        }

        finally

        {

            _generatingProposal = false;

        }

    }



    protected virtual async Task ReviewProposalAsync(HooshvareImprovementProposalDto proposal, bool approved)

    {

        if (!_canManagePrompts)

        {

            return;

        }



        await PlaygroundAppService.ReviewProposalAsync(

            proposal.Id,

            new ReviewHooshvareImprovementProposalInput

            {

                Approved = approved

            });

        await ReloadCurrentSessionAsync();

    }



    protected virtual async Task ApplyProposalAsync(HooshvareImprovementProposalDto proposal)

    {

        if (!_canManagePrompts || proposal.Status != HooshvareImprovementProposalStatus.Reviewed)

        {

            return;

        }



        var confirmed = await Message.ConfirmAsync(L["Hooshvare:ApplyProposalConfirm"]);

        if (!confirmed)

        {

            return;

        }



        await PlaygroundAppService.ApplyProposalAsync(

            proposal.Id,

            new ApplyHooshvareImprovementProposalInput

            {

                ExpectedBaseFingerprint = proposal.BaseFingerprint

            });

        await LoadAsync();

        await Message.SuccessAsync(L["Hooshvare:ProposalApplied"]);

    }



    protected virtual async Task RemoveOverrideAsync()

    {

        if (_definition?.HasActiveOverride != true || !_canManagePrompts)

        {

            return;

        }



        var confirmed = await Message.ConfirmAsync(L["Hooshvare:RemoveOverrideConfirm"]);

        if (!confirmed)

        {

            return;

        }



        _removingOverride = true;

        try

        {

            await PlaygroundAppService.RemoveOverrideAsync(HooshvareId);

            await LoadAsync();

            await Message.SuccessAsync(L["Hooshvare:OverrideRemoved"]);

        }

        finally

        {

            _removingOverride = false;

        }

    }



    protected virtual Task OnComposerTextChanged(string value)

    {

        _composerText = value;

        return Task.CompletedTask;

    }



    private async Task<bool> TryAcceptPreviewContextAsync(string prompt)

    {

        _contextValidationAttempted = true;

        var missingContextKeys = GetMissingRequiredContextKeys();

        if (missingContextKeys.Count > 0)

        {

            await RejectPreviewForContextAsync(L["Hooshvare:MissingPlaygroundContext", string.Join(", ", missingContextKeys)], prompt);

            return false;

        }



        var invalidJsonKeys = GetInvalidJsonContextKeys();

        if (invalidJsonKeys.Count > 0)

        {

            await RejectPreviewForContextAsync(L["Hooshvare:InvalidContextJson", string.Join(", ", invalidJsonKeys)], prompt);

            return false;

        }



        var invalidValueKeys = GetInvalidChoiceContextKeys();

        if (invalidValueKeys.Count > 0)

        {

            await RejectPreviewForContextAsync(L["Hooshvare:InvalidContextValue", string.Join(", ", invalidValueKeys)], prompt);

            return false;

        }



        if (ShowPreviewRagProjectPicker && _draftRagProjectIds.Count > 1 && _previewRagProjectId == Guid.Empty)

        {

            await RejectPreviewForContextAsync(L["Hooshvare:PreviewRagProjectRequired"], prompt);

            return false;

        }



        return true;

    }



    private async Task RejectPreviewForContextAsync(string message, string prompt)

    {

        _inspectorItemKey = InspectorKeyRequestContext;

        _inspectorPinned = true;

        _composerText = prompt;

        await InvokeAsync(StateHasChanged);

        await Message.WarnAsync(message);

    }



    private Task OnModelConfigurationIdChangedAsync(Guid? modelConfigurationId)

    {

        _modelConfigurationId = modelConfigurationId;

        return Task.CompletedTask;

    }

    private bool? RouteAcceptsImage =>
        _selectedRoute == null ? null : _selectedRoute.AcceptsImageInput == true;

    private bool? RouteAcceptsFile =>
        _selectedRoute == null ? null : _selectedRoute.AcceptsFileInput == true;

    private Task OnRouteChangedAsync(AIModelRouteDto? route)
    {
        _selectedRoute = route;
        return Task.CompletedTask;
    }

    private Task OnReasoningEffortChangedAsync(string? reasoningEffort)
    {
        _reasoningEffort = reasoningEffort;
        return Task.CompletedTask;

    }



    protected virtual Task OnDraftSystemPromptChanged(string? value)

    {

        _draftSystemPrompt = value ?? string.Empty;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftWorkspaceChanged(Guid value)

    {

        _draftWorkspaceId = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    private string FormatPlaygroundWorkspaceLabel(HooshvarePlaygroundWorkspaceDto workspace)

    {

        var label = $"{workspace.Name} ({workspace.Model})";

        return workspace.IsInherited ? $"{label} · {L["Hooshvare:InheritedWorkspace"]}" : label;

    }



    protected virtual Task OnDraftRagTopKChanged(string? value)

    {

        _draftRagTopK = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagMinSimilarityChanged(string? value)

    {

        _draftRagMinSimilarity = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagArticleExpandMinSimilarityChanged(string? value)

    {

        _draftRagArticleExpandMinSimilarity = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagArticleExpandMaxResultsChanged(string? value)

    {

        _draftRagArticleExpandMaxResults = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagSourceNameChanged(string? value)

    {

        _draftRagSourceName = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagFilterByProjectIdChanged(bool value)

    {

        _draftRagFilterByProjectId = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagMetadataFiltersJsonChanged(string? value)

    {

        _draftRagMetadataFiltersJson = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftUseMcpChanged(bool value)

    {

        _draftUseMcp = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftAllowedMcpToolsChanged(IReadOnlyList<string> values)

    {

        _draftAllowedMcpToolNames = values?.ToList() ?? [];

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftUseRagChanged(bool value)

    {

        _draftUseRag = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftAllowComposerEmojiChanged(bool value)

    {

        _draftAllowComposerEmoji = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftAllowComposerAudioChanged(bool value)

    {

        _draftAllowComposerAudio = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftAllowComposerAttachmentChanged(bool value)

    {

        _draftAllowComposerAttachment = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftAllowComposerContextChanged(bool value)

    {

        _draftAllowComposerContext = value;

        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnDraftRagProjectsChanged(IReadOnlyList<Guid> values)

    {

        _draftRagProjectIds = values?.Distinct().ToList() ?? [];

        if (!HasProjectIdField)

        {

            if (_previewRagProjectId != Guid.Empty && !_draftRagProjectIds.Contains(_previewRagProjectId))

            {

                _previewRagProjectId = Guid.Empty;

                _requestContextValues.Remove("projectId");

            }

            else if (_draftRagProjectIds.Count == 1)

            {

                _previewRagProjectId = _draftRagProjectIds[0];

                _requestContextValues["projectId"] = _previewRagProjectId.ToString("D");

            }

        }



        MarkDraftDirty();

        return Task.CompletedTask;

    }



    protected virtual Task OnPreviewRagProjectChanged(Guid value)

    {

        _previewRagProjectId = value;

        if (value == Guid.Empty)

        {

            _requestContextValues.Remove("projectId");

        }

        else

        {

            _requestContextValues["projectId"] = value.ToString("D");

        }



        return Task.CompletedTask;

    }



    protected virtual void BackToCatalog()

    {

        Navigation.NavigateTo("/panel/admin/ai/hooshvare");

    }



    protected virtual string FormatModelPolicySummary()

    {

        if (_definition == null || !_definition.AllowUserModelSelection)

        {

            return L["Hooshvare:ModelPolicyOff"];

        }



        if (_definition.AllowedModelConfigurationIds.Count == 0)

        {

            return L["Hooshvare:ModelPolicyOnAllRoutes"];

        }



        return L["Hooshvare:ModelPolicyOnAllowlist", _definition.AllowedModelConfigurationIds.Count];

    }



    protected virtual string FormatRagReason(string? reasonCode)

    {

        if (string.IsNullOrWhiteSpace(reasonCode))

        {

            return "—";

        }



        var key = reasonCode switch

        {

            HooshvareRagReasonCodes.PlannerPlanInvalid => "Hooshvare:RagReason:PlannerPlanInvalid",

            HooshvareRagReasonCodes.EmbeddingsModelNotConfigured => "Hooshvare:RagReason:EmbeddingsModelNotConfigured",

            HooshvareRagReasonCodes.EmbeddingsCredentialsMissing => "Hooshvare:RagReason:EmbeddingsCredentialsMissing",

            HooshvareRagReasonCodes.EmbeddingModelRetired => "Hooshvare:RagReason:EmbeddingModelRetired",

            HooshvareRagProjectResolver.NoProjectBound => "Hooshvare:RagReason:RagProjectBindingRequired",

            HooshvareRagProjectResolver.ProjectNotBound => "Hooshvare:RagReason:UnboundRagProject",

            HooshvareRagProjectResolver.ProjectSelectionRequired => "Hooshvare:RagReason:RagProjectSelectionRequired",

            _ => null

        };

        if (key == null)

        {

            var localizedReason = L[reasonCode];

            if (!localizedReason.ResourceNotFound && !string.Equals(localizedReason.Value, reasonCode, StringComparison.Ordinal))

            {

                return $"{localizedReason.Value} ({reasonCode})";

            }

            return reasonCode;

        }



        var text = L[key].Value;

        return string.IsNullOrWhiteSpace(text) || string.Equals(text, key, StringComparison.Ordinal)

            ? reasonCode

            : $"{text} ({reasonCode})";

    }



    protected virtual string FormatPreviewModel(HooshvarePlaygroundPreviewResultDto preview)

    {

        if (!string.IsNullOrWhiteSpace(preview.ModelDisplayName)

            && !string.Equals(preview.ModelDisplayName, preview.Model, StringComparison.Ordinal))

        {

            return $"{preview.ModelDisplayName} ({preview.Model})";

        }



        return preview.ModelDisplayName ?? preview.Model ?? "—";

    }



    protected virtual string GetWorkspaceRoutesUrl(Guid workspaceId) =>

        $"/panel/admin/ai/workspaces/{workspaceId}/model-configurations";



    private async Task LoadTurnsAsync(Guid sessionId)

    {

        try

        {

            _turns = await ContextUsageAppService.GetTurnsAsync(sessionId);

        }

        catch

        {

            _turns = Array.Empty<HooshvareContextTurnDto>();

        }

    }



    private async Task LoadPlaygroundContextUsageAsync(Guid sessionId)

    {

        try

        {

            var session = await ContextUsageAppService.GetSessionUsageAsync(sessionId);

            _playgroundContextUsage = session?.Usage;

        }

        catch

        {

            _playgroundContextUsage = null;

        }

    }



    private Task OnPlaygroundContextUsageChangedAsync(HooshvareContextUsageDto? usage)

    {

        _playgroundContextUsage = usage;

        return Task.CompletedTask;

    }



    protected virtual string ResolveKind(HooshvareKind kind)

    {

        var key = $"Enum:HooshvareKind:{kind}";

        var localized = L[key];

        return string.Equals(localized, key, StringComparison.Ordinal) ? kind.ToString() : localized;

    }



    protected virtual string ResolveProposalStatus(HooshvareImprovementProposalStatus status)

    {

        var key = $"Enum:HooshvareImprovementProposalStatus:{status}";

        var localized = L[key];

        return string.Equals(localized, key, StringComparison.Ordinal) ? status.ToString() : localized;

    }



    protected virtual SbColor GetProposalColor(HooshvareImprovementProposalStatus status) =>

        status switch

        {

            HooshvareImprovementProposalStatus.Reviewed => SbColor.Info,

            HooshvareImprovementProposalStatus.Applied => SbColor.Success,

            HooshvareImprovementProposalStatus.Rejected => SbColor.Danger,

            _ => SbColor.Warning

        };



    protected virtual string ResolveDiffField(string field)

    {

        var key = $"Hooshvare:DiffField:{field}";

        var localized = L[key];

        return string.Equals(localized, key, StringComparison.Ordinal) ? field : localized;

    }



    protected virtual string DisplayDiffValue(string? value) =>

        string.IsNullOrWhiteSpace(value) ? L["Hooshvare:EmptyValue"] : value;



    protected virtual string FormatNullable(int? value) => value?.ToString("N0") ?? "—";



    protected virtual string FormatContextUsage(HooshvareContextUsageDto usage) =>

        $"{usage.UsedTokens:N0} / {usage.MaxContextTokens:N0} ({usage.UsedPercent:N1}%)";



    protected virtual string ShortFingerprint(string? fingerprint) =>

        string.IsNullOrWhiteSpace(fingerprint)

            ? "—"

            : fingerprint.Length <= 12

                ? fingerprint

                : fingerprint[..12];



    protected virtual string FormatSessionTime(HooshvarePlaygroundSessionDto session) =>

        (session.LastModificationTime ?? session.CreationTime).ToLocalTime().ToString("g");



    protected virtual string ResolveSessionTitle(string? title) =>

        string.IsNullOrWhiteSpace(title) ? L["Hooshvare:NewPlaygroundSession"] : title;



    protected virtual string GetSessionClass(Guid sessionId) =>

        _detail?.Session.Id == sessionId

            ? "hooshvare-playground__session hooshvare-playground__session--active"

            : "hooshvare-playground__session";



    protected virtual IReadOnlyList<ChatContextRailItem> InspectorRailItems =>

    [

        new(InspectorKeyModelPolicy, "sliders", L["Hooshvare:ModelPolicy"]),

        new(InspectorKeyRequestContext, "file-text", L["Hooshvare:RequestContext"]),

        new(InspectorKeyDraft, "settings", L["Hooshvare:DraftConfiguration"]),

        new(InspectorKeyDiagnostics, "activity", L["Hooshvare:Diagnostics"]),

        new(InspectorKeyProposals, "sparkles", L["Hooshvare:ImprovementProposals"])

    ];



    protected virtual string InspectorPanelTitle =>

        InspectorRailItems.FirstOrDefault(item =>

            string.Equals(item.Key, _inspectorItemKey, StringComparison.Ordinal))?.Label

        ?? L["Hooshvare:RequestContext"];



    protected virtual bool IsInspectorSection(string key) =>

        string.Equals(_inspectorItemKey, key, StringComparison.Ordinal);



    protected virtual string GetPlaygroundShellClass()

    {

        var classes = new List<string>();

        if (_sessionsPinned)

        {

            classes.Add("hooshvare-playground__console--sessions-pinned");

        }



        if (_inspectorPinned)

        {

            classes.Add("hooshvare-playground__console--inspector-pinned");

        }



        return string.Join(' ', classes);

    }



    protected virtual Task OnSessionsPinnedChangedAsync(bool pinned)

    {

        _sessionsPinned = pinned;

        return Task.CompletedTask;

    }



    protected virtual Task OnInspectorPinnedChangedAsync(bool pinned)

    {

        _inspectorPinned = pinned;

        return Task.CompletedTask;

    }



    protected virtual Task OnInspectorItemChangedAsync(string key)

    {

        _inspectorItemKey = key;

        return Task.CompletedTask;

    }



    private async Task ReloadCurrentSessionAsync()

    {

        if (!IsDisposed && _detail != null)

        {

            await SelectSessionAsync(_detail.Session.Id);

        }

    }



    private void SetDraft(HooshvarePlaygroundDraftDto draft)

    {

        _draftSystemPrompt = draft.SystemPrompt;

        _draftWorkspaceId = draft.WorkspaceId;

        _draftTemperature = draft.Temperature;

        _draftUseMcp = draft.UseMcpTools;

        _draftAllowedMcpToolNames = draft.AllowedMcpToolNames.ToList();

        _webOptions = new() { UseWebSearch = draft.UseWebSearch, WebSearchMaxResults = draft.WebSearchMaxResults, WebSearchMaxPagesToFetch = draft.WebSearchMaxPagesToFetch };

        _draftUseRag = draft.UseRag;

        _draftRagTopK = HooshvareRagRuntimeOptionsFields.FormatOptional(draft.RagTopK);

        _draftRagMinSimilarity = HooshvareRagRuntimeOptionsFields.FormatOptional(draft.RagMinSimilarity);

        _draftRagArticleExpandMinSimilarity = HooshvareRagRuntimeOptionsFields.FormatOptional(

            draft.RagArticleExpandMinSimilarity);

        _draftRagArticleExpandMaxResults = HooshvareRagRuntimeOptionsFields.FormatOptional(

            draft.RagArticleExpandMaxResults);

        _draftRagSourceName = HooshvareRagSourceNames.Normalize(draft.RagSourceName);

        _draftRagFilterByProjectId = draft.RagFilterByProjectId;

        _draftRagMetadataFiltersJson = HooshvareRagRuntimeOptionsDefaults.FormatMetadataFiltersJson(

            draft.RagMetadataFilters);

        _draftRagProjectIds = draft.RagProjectIds.ToList();

        _draftAllowComposerEmoji = draft.AllowComposerEmoji;

        _draftAllowComposerAudio = draft.AllowComposerAudio;

        _draftAllowComposerAttachment = draft.AllowComposerAttachment;

        _draftAllowComposerContext = draft.AllowComposerContext;

        if (!HasProjectIdField)

        {

            _previewRagProjectId = _draftRagProjectIds.Count == 1

                ? _draftRagProjectIds[0]

                : _requestContextValues.TryGetValue("projectId", out var rawProjectId)

                    && Guid.TryParse(rawProjectId, out var projectId)

                    && _draftRagProjectIds.Contains(projectId)

                        ? projectId

                        : Guid.Empty;

            if (_previewRagProjectId == Guid.Empty)

            {

                _requestContextValues.Remove("projectId");

            }

            else

            {

                _requestContextValues["projectId"] = _previewRagProjectId.ToString("D");

            }

        }



        _draftDirty = false;

    }



    private IReadOnlyList<HooshvarePlaygroundContextFieldDto> ContextFields =>

        _definition?.ContextFields ?? [];



    private bool HasProjectIdField =>

        ContextFields.Any(item => string.Equals(item.Key, "projectId", StringComparison.OrdinalIgnoreCase));



    private bool IsDraftHooshvareKnowledgeSource =>

        HooshvareRagSourceNames.IsHooshvareKnowledgeBase(_draftRagSourceName);



    private bool ShowPreviewRagProjectPicker =>

        _definition != null

        && !HasProjectIdField

        && _draftUseRag

        && !IsDraftHooshvareKnowledgeSource

        && _draftRagProjectIds.Count > 0;



    private bool HasUnboundRagProjectWarning =>

        HasProjectIdField

        && _draftUseRag

        && !IsDraftHooshvareKnowledgeSource

        && Guid.TryParse(GetRequestContextValue("projectId"), out var projectId)

        && !_draftRagProjectIds.Contains(projectId);



    private void InitializeRequestContext()

    {

        var next = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in ContextFields)

        {

            if (_requestContextValues.TryGetValue(field.Key, out var existing)

                && !string.IsNullOrWhiteSpace(existing))

            {

                next[field.Key] = existing;

            }

            else if (field.ValueKind == HooshvareContextFieldKind.Boolean)

            {

                next[field.Key] = "false";

            }

            else

            {

                next[field.Key] = GetDefaultContextValue(field);

            }

        }



        if (!HasProjectIdField && !IsDraftHooshvareKnowledgeSource && _draftRagProjectIds.Count == 1)

        {

            next["projectId"] = _draftRagProjectIds[0].ToString("D");

        }



        _requestContextValues = next;

    }



    private async Task OnRequestContextValueChangedAsync(HooshvarePlaygroundContextFieldDto field, string? value)

    {

        _requestContextValues[field.Key] = value ?? string.Empty;

        ClearDependentValues(field.Key);

        await LoadDependentCatalogsAsync(field.Key);

        await HydrateContextFromFieldAsync(field);

        await ApplyPlaygroundSessionContextAsync();

    }



    private static string GetDefaultContextValue(HooshvarePlaygroundContextFieldDto field)

    {

        return field.Key.ToLowerInvariant() switch

        {

            "confirmation" => "preview",

            "placeholders" => "[]",

            "currentvalues" => "{}",

            _ => string.Empty

        };

    }



    private async Task ApplyStaticContextDefaultsAsync()

    {

        if (ContextFields.Any(item =>

            string.Equals(item.Source, HooshvareContextCatalogSources.Calendars, StringComparison.Ordinal)))

        {

            await MergeHydratedValuesAsync(

                HooshvareContextCatalogSources.Calendars,

                GetRequestContextValue("calendarId"),

                parent: null,

                overwriteEmptyOnly: true);

        }

    }



    private async Task ApplyPlaygroundSessionContextAsync()

    {

        if (_detail == null)

        {

            return;

        }



        await EnsureCurrentSessionInCatalogsAsync();

        if (!HasSessionContextFields())

        {

            return;

        }



        var currentPlaygroundId = _detail.Session.Id.ToString("D");

        var sessionId = GetRequestContextValue("sessionId");

        var retargetToPlayground = string.IsNullOrWhiteSpace(sessionId)

            || IsPlaygroundOwnedSession(sessionId);

        if (retargetToPlayground)

        {

            sessionId = currentPlaygroundId;

            if (ContextFields.Any(item => string.Equals(item.Key, "sessionId", StringComparison.OrdinalIgnoreCase)))

            {

                _requestContextValues["sessionId"] = sessionId;

            }

        }



        var source = ContextFields

            .FirstOrDefault(item =>

                string.Equals(item.Source, HooshvareContextCatalogSources.LiveChatSessions, StringComparison.Ordinal)

                || string.Equals(item.Source, HooshvareContextCatalogSources.ChatSessions, StringComparison.Ordinal))

            ?.Source

            ?? HooshvareContextCatalogSources.PlaygroundSession;



        await MergeHydratedValuesAsync(

            source,

            sessionId,

            GetRequestContextValue("projectId"),

            overwriteEmptyOnly: !retargetToPlayground,

            sessionKeysOnly: true);

    }



    private bool HasSessionContextFields() =>

        ContextFields.Any(item =>

            string.Equals(item.Key, "sessionId", StringComparison.OrdinalIgnoreCase)

            || string.Equals(item.Key, "conversation", StringComparison.OrdinalIgnoreCase)

            || string.Equals(item.Key, "customer", StringComparison.OrdinalIgnoreCase)

            || string.Equals(item.Source, HooshvareContextCatalogSources.LiveChatSessions, StringComparison.Ordinal)

            || string.Equals(item.Source, HooshvareContextCatalogSources.ChatSessions, StringComparison.Ordinal));



    private bool IsPlaygroundOwnedSession(string? sessionId) =>

        Guid.TryParse(sessionId, out var parsed)

        && (_detail?.Session.Id == parsed || _sessions.Any(item => item.Id == parsed));



    private async Task HydrateContextFromFieldAsync(HooshvarePlaygroundContextFieldDto field)

    {

        if (string.IsNullOrWhiteSpace(field.Source)

            || string.IsNullOrWhiteSpace(GetRequestContextValue(field.Key)))

        {

            return;

        }



        await MergeHydratedValuesAsync(

            field.Source,

            GetRequestContextValue(field.Key),

            string.IsNullOrWhiteSpace(field.DependsOn) ? null : GetRequestContextValue(field.DependsOn));

    }



    private async Task MergeHydratedValuesAsync(

        string source,

        string? value,

        string? parent,

        bool overwriteEmptyOnly = false,

        bool sessionKeysOnly = false)

    {

        try

        {

            var result = await PlaygroundAppService.GetContextValuesAsync(

                new GetHooshvarePlaygroundContextValuesInput

                {

                    Source = source,

                    Value = value,

                    ParentValue = parent,

                    PlaygroundSessionId = _detail?.Session.Id

                });

            foreach (var pair in result.Values)

            {

                var field = ContextFields.FirstOrDefault(item =>

                    string.Equals(item.Key, pair.Key, StringComparison.OrdinalIgnoreCase));

                if (field == null)

                {

                    continue;

                }



                if (sessionKeysOnly && !IsSessionStitchKey(pair.Key))

                {

                    continue;

                }



                if (field.AllowedValues.Count > 0

                    && !field.AllowedValues.Contains(pair.Value, StringComparer.OrdinalIgnoreCase))

                {

                    continue;

                }



                if (overwriteEmptyOnly

                    && _requestContextValues.TryGetValue(pair.Key, out var existing)

                    && !string.IsNullOrWhiteSpace(existing))

                {

                    continue;

                }



                _requestContextValues[pair.Key] = pair.Value;

            }

        }

        catch

        {

            if (string.Equals(source, HooshvareContextCatalogSources.LiveChatSessions, StringComparison.Ordinal)

                || string.Equals(source, HooshvareContextCatalogSources.ChatSessions, StringComparison.Ordinal)

                || string.Equals(source, HooshvareContextCatalogSources.PlaygroundSession, StringComparison.Ordinal))

            {

                FillConversationFromCurrentSession();

            }

        }

    }



    private void FillConversationFromCurrentSession()

    {

        var sessionId = GetRequestContextValue("sessionId");

        if (string.IsNullOrWhiteSpace(sessionId) && _detail != null)

        {

            sessionId = _detail.Session.Id.ToString("D");

            if (ContextFields.Any(item => string.Equals(item.Key, "sessionId", StringComparison.OrdinalIgnoreCase)))

            {

                _requestContextValues["sessionId"] = sessionId;

            }

        }



        if (string.IsNullOrWhiteSpace(sessionId)

            || !ContextFields.Any(item => string.Equals(item.Key, "conversation", StringComparison.OrdinalIgnoreCase)))

        {

            return;

        }



        if (string.IsNullOrWhiteSpace(GetRequestContextValue("conversation")))

        {

            _requestContextValues["conversation"] = JsonSerializer.Serialize(new { SessionId = sessionId });

        }

    }



    private static bool IsSessionStitchKey(string key) =>

        string.Equals(key, "sessionId", StringComparison.OrdinalIgnoreCase)

        || string.Equals(key, "conversation", StringComparison.OrdinalIgnoreCase)

        || string.Equals(key, "customer", StringComparison.OrdinalIgnoreCase)

        || string.Equals(key, "channel", StringComparison.OrdinalIgnoreCase);



    private Task EnsureCurrentSessionInCatalogsAsync()

    {

        if (_detail == null)

        {

            return Task.CompletedTask;

        }



        var sessionId = _detail.Session.Id.ToString("D");

        var label = string.IsNullOrWhiteSpace(_detail.Session.Title)

            ? L["Hooshvare:CurrentPlaygroundSession"]

            : $"{L["Hooshvare:CurrentPlaygroundSession"]} · {_detail.Session.Title}";

        foreach (var field in ContextFields.Where(item =>

            string.Equals(item.Source, HooshvareContextCatalogSources.LiveChatSessions, StringComparison.Ordinal)

            || string.Equals(item.Source, HooshvareContextCatalogSources.ChatSessions, StringComparison.Ordinal)))

        {

            var parent = string.IsNullOrWhiteSpace(field.DependsOn)

                ? null

                : GetRequestContextValue(field.DependsOn);

            var cacheKey = GetCatalogCacheKey(field.Source!, parent);

            if (!_contextCatalogs.TryGetValue(cacheKey, out var items))

            {

                items = [];

                _contextCatalogs[cacheKey] = items;

            }



            if (items.TrueForAll(item => !string.Equals(item.Value, sessionId, StringComparison.OrdinalIgnoreCase)))

            {

                items.Insert(0, new HooshvarePlaygroundCatalogItemDto

                {

                    Value = sessionId,

                    Label = label

                });

            }

        }



        return Task.CompletedTask;

    }



    private Task OnBooleanContextChangedAsync(HooshvarePlaygroundContextFieldDto field, bool value)

    {

        _requestContextValues[field.Key] = value ? "true" : "false";

        return Task.CompletedTask;

    }



    private string GetRequestContextValue(string key) =>

        _requestContextValues.TryGetValue(key, out var value) ? value : string.Empty;



    private bool GetBooleanContextValue(string key) =>

        bool.TryParse(GetRequestContextValue(key), out var value) && value;



    private string GetContextFieldLabel(string key)

    {

        var localizationKey = $"Hooshvare:Context:{key}";

        var localized = L[localizationKey];

        return string.Equals(localized, localizationKey, StringComparison.Ordinal) ? key : localized;

    }



    private string? GetContextFieldHint(HooshvarePlaygroundContextFieldDto field)

    {

        var localizationKey = $"Hooshvare:ContextHint:{field.Key}";

        var localized = L[localizationKey];

        if (!string.Equals(localized, localizationKey, StringComparison.Ordinal))

        {

            return localized;

        }



        return field.ValueKind == HooshvareContextFieldKind.Json

            ? L["Hooshvare:ContextHint:Json"].Value

            : null;

    }



    private bool IsCatalogSelect(HooshvarePlaygroundContextFieldDto field) =>

        !string.IsNullOrWhiteSpace(field.Source) && GetCatalogItems(field).Count > 0;



    private static bool IsChoiceSelect(HooshvarePlaygroundContextFieldDto field) =>

        field.AllowedValues.Count > 0

        && field.ValueKind is HooshvareContextFieldKind.Enum

            or HooshvareContextFieldKind.Culture

            or HooshvareContextFieldKind.MultiEnum;



    private static bool IsMultilineContextField(HooshvarePlaygroundContextFieldDto field) =>

        field.ValueKind is HooshvareContextFieldKind.LongText or HooshvareContextFieldKind.Json;



    private bool IsContextFieldLocked(HooshvarePlaygroundContextFieldDto field) =>

        !string.IsNullOrWhiteSpace(field.DependsOn)

        && string.IsNullOrWhiteSpace(GetRequestContextValue(field.DependsOn));



    private IReadOnlyList<HooshvarePlaygroundCatalogItemDto> GetCatalogItems(HooshvarePlaygroundContextFieldDto field)

    {

        if (string.IsNullOrWhiteSpace(field.Source))

        {

            return [];

        }



        var parent = string.IsNullOrWhiteSpace(field.DependsOn)

            ? null

            : GetRequestContextValue(field.DependsOn);

        if (!_contextCatalogs.TryGetValue(GetCatalogCacheKey(field.Source, parent), out var items))

        {

            items = [];

        }



        var current = GetRequestContextValue(field.Key);

        if (string.Equals(field.Key, "versionId", StringComparison.OrdinalIgnoreCase)

            && current.StartsWith("current-draft:", StringComparison.OrdinalIgnoreCase)

            && items.TrueForAll(item => !string.Equals(item.Value, current, StringComparison.Ordinal)))

        {

            items = items

                .Append(new HooshvarePlaygroundCatalogItemDto

                {

                    Value = current,

                    Label = L["Hooshvare:CurrentDraftVersion"]

                })

                .ToList();

        }



        return items;

    }



    private static string GetCatalogCacheKey(string source, string? parent) =>

        $"{source}|{parent ?? string.Empty}";



    private void ClearDependentValues(string key)

    {

        foreach (var child in ContextFields.Where(field =>

            string.Equals(field.DependsOn, key, StringComparison.OrdinalIgnoreCase)))

        {

            _requestContextValues[child.Key] = child.ValueKind == HooshvareContextFieldKind.Boolean

                ? "false"

                : string.Empty;

            ClearDependentValues(child.Key);

        }

    }



    private async Task LoadAllContextCatalogsAsync()

    {

        foreach (var field in ContextFields)

        {

            await EnsureCatalogAsync(field);

        }

    }



    private async Task LoadDependentCatalogsAsync(string key)

    {

        foreach (var field in ContextFields.Where(item =>

            string.Equals(item.DependsOn, key, StringComparison.OrdinalIgnoreCase)))

        {

            await EnsureCatalogAsync(field);

            await LoadDependentCatalogsAsync(field.Key);

        }

    }



    private async Task EnsureCatalogAsync(HooshvarePlaygroundContextFieldDto field)

    {

        if (string.IsNullOrWhiteSpace(field.Source))

        {

            return;

        }



        var parent = string.IsNullOrWhiteSpace(field.DependsOn)

            ? null

            : GetRequestContextValue(field.DependsOn);

        var cacheKey = GetCatalogCacheKey(field.Source, parent);

        if (!string.IsNullOrWhiteSpace(field.DependsOn) && string.IsNullOrWhiteSpace(parent))

        {

            _contextCatalogs[cacheKey] = [];

            return;

        }



        try

        {

            _contextCatalogs[cacheKey] = await PlaygroundAppService.GetContextCatalogAsync(

                new GetHooshvarePlaygroundCatalogInput

                {

                    Source = field.Source,

                    ParentValue = parent,

                    PlaygroundSessionId = _detail?.Session.Id

                });

        }

        catch

        {

            _contextCatalogs[cacheKey] = [];

        }



        await EnsureCurrentSessionInCatalogsAsync();

    }



    private bool IsInvalidJson(HooshvarePlaygroundContextFieldDto field)

    {

        if (field.ValueKind != HooshvareContextFieldKind.Json)

        {

            return false;

        }



        var value = GetRequestContextValue(field.Key);

        if (string.IsNullOrWhiteSpace(value) || HooshvareContextSentinels.IsSentinel(value))

        {

            return false;

        }



        try

        {

            using var document = JsonDocument.Parse(value);

            return false;

        }

        catch (JsonException)

        {

            return true;

        }

    }



    private IReadOnlyList<string> GetMissingRequiredContextKeys()

    {

        var requiredKeys = ContextFields.Count > 0

            ? ContextFields.Where(field => field.Required).Select(field => field.Key).ToList()

            : _definition?.RequiredContextKeys ?? [];



        return requiredKeys

            .Where(key => string.IsNullOrWhiteSpace(GetRequestContextValue(key)))

            .Select(GetContextFieldLabel)

            .ToList();

    }



    private IReadOnlyList<string> GetInvalidJsonContextKeys() =>

        ContextFields

            .Where(IsInvalidJson)

            .Select(field => GetContextFieldLabel(field.Key))

            .ToList();



    private IReadOnlyList<string> GetInvalidChoiceContextKeys() =>

        ContextFields

            .Where(field =>

                IsChoiceSelect(field)

                && !string.IsNullOrWhiteSpace(GetRequestContextValue(field.Key))

                && !field.AllowedValues.Contains(

                    GetRequestContextValue(field.Key),

                    field.ValueKind is HooshvareContextFieldKind.Culture or HooshvareContextFieldKind.Enum

                        ? StringComparer.OrdinalIgnoreCase

                        : StringComparer.Ordinal))

            .Select(field => GetContextFieldLabel(field.Key))

            .ToList();



    private bool HasContextValidationIssues =>

        _contextValidationAttempted

        && (GetMissingRequiredContextKeys().Count > 0

            || GetInvalidJsonContextKeys().Count > 0

            || GetInvalidChoiceContextKeys().Count > 0

            || (ShowPreviewRagProjectPicker && _draftRagProjectIds.Count > 1 && _previewRagProjectId == Guid.Empty));



    private bool IsRequiredContextMissing(HooshvarePlaygroundContextFieldDto field) =>

        field.Required && string.IsNullOrWhiteSpace(GetRequestContextValue(field.Key));



    private bool IsInvalidChoice(HooshvarePlaygroundContextFieldDto field) =>

        IsChoiceSelect(field)

        && !string.IsNullOrWhiteSpace(GetRequestContextValue(field.Key))

        && !field.AllowedValues.Contains(

            GetRequestContextValue(field.Key),

            field.ValueKind is HooshvareContextFieldKind.Culture or HooshvareContextFieldKind.Enum

                ? StringComparer.OrdinalIgnoreCase

                : StringComparer.Ordinal);



    private bool IsContextFieldError(HooshvarePlaygroundContextFieldDto field) =>

        IsInvalidJson(field)

        || IsInvalidChoice(field)

        || (_contextValidationAttempted && IsRequiredContextMissing(field));



    private string? GetContextFieldErrorMessage(HooshvarePlaygroundContextFieldDto field)

    {

        var fieldLabel = GetContextFieldLabel(field.Key);

        if (IsInvalidJson(field))

        {

            return L["Hooshvare:InvalidContextJson", fieldLabel];

        }



        if (IsInvalidChoice(field))

        {

            return L["Hooshvare:InvalidContextValue", fieldLabel];

        }



        if (_contextValidationAttempted && IsRequiredContextMissing(field))

        {

            return L["Hooshvare:ContextRequired", fieldLabel];

        }



        return null;

    }



    private string GetContextFieldDisplayLabel(HooshvarePlaygroundContextFieldDto field)

    {

        var fieldLabel = GetContextFieldLabel(field.Key);

        return field.Required ? $"{fieldLabel} *" : fieldLabel;

    }



    private string? BuildRequestContextMetadataJson()

    {

        if (_definition == null)

        {

            return null;

        }



        var values = _requestContextValues

            .Select(pair => new KeyValuePair<string, string>(pair.Key, pair.Value))

            .Where(pair => !string.IsNullOrWhiteSpace(pair.Value))

            .ToDictionary(pair => pair.Key, pair => pair.Value.Trim(), StringComparer.OrdinalIgnoreCase);



        if (values.TryGetValue("body", out var body)

            && !string.IsNullOrWhiteSpace(body)

            && (!values.TryGetValue("selectedMarkdown", out var selectedMarkdown)

                || string.IsNullOrWhiteSpace(selectedMarkdown)))

        {

            values["selectedMarkdown"] = body;

        }



        return values.Count == 0

            ? null

            : HooshvareRequestContextMetadata.BuildJson(values);

    }



    private void MapTimeline()

    {

        _timeline = _detail?.Messages.Select(ToTimelineMessage).ToList() ?? [];

    }



    private void AppendOptimisticUserMessage(string body)

    {

        var messages = _timeline.ToList();

        messages.Add(new ChatTimelineMessage

        {

            Id = Guid.NewGuid(),

            Body = body,

            CreationTime = DateTime.Now,

            SenderKind = ChatMessageSenderKind.Operator,

            SenderDisplayName = ResolveMessageSender("user"),

            IsOwn = true,

            Payload = "user"

        });

        _timeline = messages;

    }



    private ChatTimelineMessage ToTimelineMessage(HooshvarePlaygroundMessageDto message)

    {

        var isUser = IsAdminMessage(message.Role);

        return new ChatTimelineMessage

        {

            Id = message.Id,

            Body = message.Content,

            CreationTime = message.CreationTime,

            SenderKind = isUser ? ChatMessageSenderKind.Operator : ChatMessageSenderKind.Assistant,

            SenderDisplayName = ResolveMessageSender(message.Role),

            IsOwn = isUser,

            Payload = message

        };

    }



    private void AppendAssistantNotice(string body)

    {

        var messages = _timeline.ToList();

        messages.Add(new ChatTimelineMessage

        {

            Id = Guid.NewGuid(),

            Body = body,

            CreationTime = DateTime.Now,

            SenderKind = ChatMessageSenderKind.Assistant,

            SenderDisplayName = ResolveMessageSender("assistant"),

            IsOwn = false

        });

        _timeline = messages;

    }



    private string ResolveMessageSender(string role)

    {

        var key = $"Hooshvare:PlaygroundRole:{role}";

        var localized = L[key];

        return string.Equals(localized, key, StringComparison.Ordinal) ? role : localized;

    }



    private static bool IsAdminMessage(string role) =>

        string.Equals(role, "user", StringComparison.OrdinalIgnoreCase)

        || string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase);



    private string FormatRagProjectLabel(HooshvarePlaygroundRagProjectDto project)

    {

        var status = project.IsRagReady

            ? L["Hooshvare:RagProjectReady"]

            : L["Hooshvare:RagProjectNotReadyStatus"];

        return $"{project.Name} ({project.Slug}) · {status}";

    }



    private string FormatMcpToolLabel(HooshvarePlaygroundMcpToolDto tool)

    {

        if (string.IsNullOrWhiteSpace(tool.Source))

        {

            return tool.Name;

        }



        return $"{tool.Name} ({tool.Source})";

    }



    private void MarkDraftDirty()

    {

        if (_canEdit || _canManagePrompts)

        {

            _draftDirty = true;

        }

    }

}

