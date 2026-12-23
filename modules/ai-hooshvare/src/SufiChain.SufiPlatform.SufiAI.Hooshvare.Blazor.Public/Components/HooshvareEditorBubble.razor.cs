using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Microsoft.Extensions.Logging;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



/// <summary>

/// Floating, composer-only hooshvare prompt that sits on top of a document editor.

/// It sends prompts into the shared <see cref="ChatMessengerState"/>. The

/// conversation timeline lives in <see cref="HooshvareEditorRail"/>. Document

/// changes are applied inline by the host editor.

/// Stack, top to bottom inside the card: optional <see cref="HeaderContent"/>, then the

/// reply preview, then the composer. While a turn is running, a veil blurs the

/// document and centers the thinking bubble. The composer card stays sharp above it.

/// A switch that changes

/// which Hooshvare receives the next message belongs in <see cref="HeaderContent"/>.

/// <see cref="ComposerToolbar"/> is for message tools and message context only.

/// </summary>

public partial class HooshvareEditorBubble : AIHooshvarePublicComponentBase

{

    [Inject] private IEnumerable<IHooshvareEditorAssistant> EditorAssistants { get; set; } = [];



    [Parameter] public string Title { get; set; } = string.Empty;

    [Parameter] public string? ConversationTitle { get; set; }

    [Parameter] public bool IsAvailable { get; set; } = true;

    [Parameter] public string? UnavailableMessage { get; set; }

    [Parameter] public string? Placeholder { get; set; }

    [Parameter] public ChatMessengerState State { get; set; } = new();

    [Parameter] public Guid? ComposerSessionId { get; set; }

    [Parameter] public IReadOnlyList<string> ShortcutPrompts { get; set; } = Array.Empty<string>();

    [Parameter] public EventCallback<string> OnShortcutSelected { get; set; }

    [Parameter] public EventCallback<ChatComposerSendRequest> OnSendMessage { get; set; }

    [Parameter] public EventCallback OnStop { get; set; }

    /// <summary>
    /// Host chrome above the thinking row, the reply preview, and the composer.
    /// Use it for a mode that selects which Hooshvare receives the next message.
    /// </summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>
    /// Message tools merged into the composer overflow. Do not put a Hooshvare
    /// type switch here; use <see cref="HeaderContent"/>.
    /// </summary>
    [Parameter] public RenderFragment? ComposerToolbar { get; set; }

    [Parameter] public Guid HooshvareId { get; set; }

    [Parameter] public Guid WorkspaceId { get; set; }

    [Parameter] public bool AllowUserModelSelection { get; set; }

    [Parameter] public bool AllowComposerEmoji { get; set; } = true;

    [Parameter] public bool AllowComposerAudio { get; set; }

    [Parameter] public bool AllowComposerAttachment { get; set; }

    [Parameter] public Guid? ModelConfigurationId { get; set; }

    [Parameter] public EventCallback<Guid?> ModelConfigurationIdChanged { get; set; }

    [Parameter] public HooshvareContextUsageDto? ContextUsage { get; set; }

    [Parameter] public bool ShowContextUsage { get; set; } = true;

    [Parameter] public EventCallback MessagesCleared { get; set; }

    /// <summary>

    /// Latest assistant reply (Markdown) that produced no inline document change.

    /// The host sets it after a send and clears it on <see cref="ReplyPreviewDismissed"/>.

    /// </summary>

    [Parameter] public string? ReplyPreview { get; set; }

    [Parameter] public EventCallback ReplyPreviewDismissed { get; set; }

    /// <summary>
    /// True when <see cref="ReplyPreview"/> is a failure notice, not a model reply (#340). A notice must read as
    /// a problem the user can retry, not as the assistant's answer.
    /// </summary>
    [Parameter] public bool ReplyPreviewIsNotice { get; set; }

    /// <summary>Raised when the user asks to see the full conversation (host opens the rail).</summary>

    [Parameter] public EventCallback OnOpenConversation { get; set; }

    [Parameter] public string? SignInUrl { get; set; }

    [Parameter] public bool RequireSessionForRichActions { get; set; } = true;

    [Parameter] public string? HooshvareKey { get; set; }

    [Parameter] public string? Class { get; set; }



    private RenderFragment? _composerToolbar;

    private RenderFragment? _fragmentHostToolbar;

    private Guid _fragmentHooshvareId;

    private Guid _fragmentWorkspaceId;

    private bool _fragmentAllowSelection;

    private Guid? _fragmentModelConfigurationId;
    private string? _reasoningEffort;
    private AIModelRouteDto? _selectedRoute;

    private Guid? _fragmentComposerSessionId;

    private bool _fragmentDisabled;

    private HooshvareContextUsageDto? _fragmentUsage;

    private bool _fragmentShowUsage;

    private IReadOnlyList<string> _presetPrompts = Array.Empty<string>();

    private string? _loadedPresetKey;

    private ChatMessengerState? _subscribedState;

    private IHooshvareContextUsageAppService HooshvareContextUsageAppService =>

        LazyGetRequiredService(ref _hooshvareContextUsageAppService);



    private IHooshvareContextUsageAppService? _hooshvareContextUsageAppService;

    private HooshvareContextUsageDto? _loadedUsage;

    private Guid? _loadedUsageSessionId;

    private bool _wasWaitingForAi;



    protected HooshvareContextUsageDto? EffectiveContextUsage => ContextUsage ?? _loadedUsage;



    protected bool IsThinking => IsAvailable && State.IsWaitingForAiResponse;

    protected bool IsComposerDisabled =>

        State.IsSendingMessage ||

        State.IsWaitingForAiResponse ||

        State.SelectedSession?.Status == ChatSessionStatus.Closed;



    protected bool HasReplyPreview => !string.IsNullOrWhiteSpace(ReplyPreview);



    protected RenderFragment? EffectiveComposerToolbar => _composerToolbar;



    protected string EffectiveTitle =>

        string.IsNullOrWhiteSpace(Title)

            ? ConversationTitle ?? L["Hooshvare:OpenActiveSession"]

            : Title;



    protected string EffectivePlaceholder =>

        string.IsNullOrWhiteSpace(Placeholder)

            ? L["Hooshvare:EditorPromptPlaceholder"]

            : Placeholder;



    protected IReadOnlyList<string> EffectiveShortcutPrompts

    {

        get

        {

            var merged = new List<string>();

            foreach (var item in ShortcutPrompts.Concat(_presetPrompts))

            {

                if (!string.IsNullOrWhiteSpace(item) &&

                    !merged.Contains(item, StringComparer.OrdinalIgnoreCase))

                {

                    merged.Add(item);

                }

            }



            return merged;

        }

    }



    protected override async Task OnParametersSetAsync()

    {

        SubscribeToState();

        await LoadPresetsAsync();

        await RefreshContextUsageAsync();

        RebuildComposerToolbar();

    }



    private async Task RefreshContextUsageAsync()

    {

        var waiting = State.IsWaitingForAiResponse;

        var shouldRefreshAfterAi = _wasWaitingForAi && !waiting;

        _wasWaitingForAi = waiting;



        if (ShowContextUsage && ContextUsage == null)

        {

            if (ComposerSessionId != _loadedUsageSessionId || shouldRefreshAfterAi)

            {

                await LoadContextUsageAsync();

            }

        }

        else if (ContextUsage != null)

        {

            _loadedUsage = null;

            _loadedUsageSessionId = ComposerSessionId;

        }

        else if (!ShowContextUsage)

        {

            _loadedUsage = null;

            _loadedUsageSessionId = null;

        }

    }



    private async Task LoadContextUsageAsync()

    {

        _loadedUsageSessionId = ComposerSessionId;



        if (!ComposerSessionId.HasValue)

        {

            _loadedUsage = null;

            return;

        }



        try

        {

            var session = await HooshvareContextUsageAppService.GetSessionUsageAsync(ComposerSessionId.Value);

            _loadedUsage = session?.Usage;

        }

        catch (Exception ex)

        {

            Logger.LogDebug(ex, "Hooshvare context usage unavailable for session {SessionId}", ComposerSessionId);

            _loadedUsage = null;

        }

    }



    private void SubscribeToState()

    {

        if (ReferenceEquals(_subscribedState, State))

        {

            return;

        }



        if (_subscribedState != null)

        {

            _subscribedState.StateChanged -= OnStateChanged;

        }



        _subscribedState = State;

        _subscribedState.StateChanged += OnStateChanged;

    }



    private void OnStateChanged()

    {

        _ = InvokeAsync(async () =>

        {

            await RefreshContextUsageAsync();

            RebuildComposerToolbar();

            await InvokeAsync(StateHasChanged);

        });

    }



    private async Task LoadPresetsAsync()

    {

        if (string.Equals(_loadedPresetKey, HooshvareKey, StringComparison.Ordinal) ||

            string.IsNullOrWhiteSpace(HooshvareKey))

        {

            return;

        }



        _loadedPresetKey = HooshvareKey;

        var assistant = EditorAssistants.FirstOrDefault(item =>

            string.Equals(item.HooshvareKey, HooshvareKey, StringComparison.Ordinal));

        if (assistant == null)

        {

            _presetPrompts = Array.Empty<string>();

            return;

        }



        var presets = await assistant.GetPresetsAsync();

        _presetPrompts = presets

            .Select(item => item.Label)

            .Where(item => !string.IsNullOrWhiteSpace(item))

            .ToList();

    }



    private void RebuildComposerToolbar()

    {

        var disabled = IsComposerDisabled;

        var usage = EffectiveContextUsage;

        var showUsage = ShowContextUsage && usage != null;



        // Keep RenderFragment identity stable across unrelated host re-renders

        // so ChatComposer does not remount and drop focus.

        if (ReferenceEquals(_fragmentHostToolbar, ComposerToolbar) &&

            _fragmentHooshvareId == HooshvareId &&

            _fragmentWorkspaceId == WorkspaceId &&

            _fragmentAllowSelection == AllowUserModelSelection &&

            _fragmentModelConfigurationId == ModelConfigurationId &&

            _fragmentComposerSessionId == ComposerSessionId &&

            _fragmentDisabled == disabled &&

            ReferenceEquals(_fragmentUsage, usage) &&

            _fragmentShowUsage == showUsage)

        {

            return;

        }



        _fragmentHostToolbar = ComposerToolbar;

        _fragmentHooshvareId = HooshvareId;

        _fragmentWorkspaceId = WorkspaceId;

        _fragmentAllowSelection = AllowUserModelSelection;

        _fragmentModelConfigurationId = ModelConfigurationId;

        _fragmentComposerSessionId = ComposerSessionId;

        _fragmentDisabled = disabled;

        _fragmentUsage = usage;

        _fragmentShowUsage = showUsage;



        var showSelector = HooshvareId != Guid.Empty && WorkspaceId != Guid.Empty;

        if (!showSelector && !showUsage && ComposerToolbar == null)

        {

            _composerToolbar = null;

            return;

        }



        var hostToolbar = ComposerToolbar;

        _composerToolbar = builder =>

        {

            if (showUsage)

            {

                builder.OpenComponent<HooshvareContextUsageToolbar>(0);

                builder.AddAttribute(1, nameof(HooshvareContextUsageToolbar.Usage), usage);

                builder.AddAttribute(2, nameof(HooshvareContextUsageToolbar.UsageChanged),

                    EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnLocalUsageChangedAsync));

                builder.AddAttribute(3, nameof(HooshvareContextUsageToolbar.MessagesCleared),

                    EventCallback.Factory.Create(this, OnMessagesClearedAsync));

                builder.CloseComponent();

            }



            if (showSelector)

            {

                builder.OpenComponent<HooshvareModelSelector>(10);

                builder.AddAttribute(11, nameof(HooshvareModelSelector.HooshvareId), HooshvareId);

                builder.AddAttribute(12, nameof(HooshvareModelSelector.WorkspaceId), WorkspaceId);

                builder.AddAttribute(13, nameof(HooshvareModelSelector.AllowUserModelSelection), AllowUserModelSelection);

                builder.AddAttribute(14, nameof(HooshvareModelSelector.SessionId), ComposerSessionId);

                builder.AddAttribute(15, nameof(HooshvareModelSelector.ModelConfigurationId), ModelConfigurationId);

                builder.AddAttribute(16, nameof(HooshvareModelSelector.ModelConfigurationIdChanged),

                    EventCallback.Factory.Create<Guid?>(this, OnModelConfigurationIdChangedAsync));

                builder.AddAttribute(17, nameof(HooshvareModelSelector.Disabled), disabled);

                builder.AddAttribute(18, nameof(HooshvareModelSelector.Compact), true);
                builder.AddAttribute(19, nameof(HooshvareModelSelector.ReasoningEffort), _reasoningEffort);
                builder.AddAttribute(20, nameof(HooshvareModelSelector.ReasoningEffortChanged),
                    EventCallback.Factory.Create<string?>(this, value =>
                    {
                        _reasoningEffort = value;
                        return Task.CompletedTask;
                    }));
                builder.AddAttribute(21, nameof(HooshvareModelSelector.RouteChanged),
                    EventCallback.Factory.Create<AIModelRouteDto?>(this, OnRouteChangedAsync));

                builder.CloseComponent();

            }



            if (hostToolbar != null)

            {

                builder.AddContent(30, hostToolbar);

            }

        };

    }



    private Task OnLocalUsageChangedAsync(HooshvareContextUsageDto? usage)

    {

        if (ContextUsage != null)

        {

            return Task.CompletedTask;

        }



        _loadedUsage = usage;

        _fragmentUsage = null;

        RebuildComposerToolbar();

        return InvokeAsync(StateHasChanged);

    }



    private async Task OnMessagesClearedAsync()

    {

        State.ClearMessages();

        await MessagesCleared.InvokeAsync();

        await InvokeAsync(StateHasChanged);

    }



    protected Task OnDraftChangedAsync(string draft)

    {

        State.DraftMessage = draft;

        return Task.CompletedTask;

    }



    protected Task OnDraftAttachmentsChangedAsync(List<Guid> attachmentFileIds)

    {

        State.DraftAttachmentFileIds = attachmentFileIds;

        return Task.CompletedTask;

    }



    protected Task OnDraftMetadataChangedAsync(ChatMessageMetadataModel? metadata)

    {

        State.DraftMetadata = metadata;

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

    private Task OnModelConfigurationIdChangedAsync(Guid? modelConfigurationId)

    {

        ModelConfigurationId = modelConfigurationId;

        _fragmentModelConfigurationId = modelConfigurationId;

        return ModelConfigurationIdChanged.InvokeAsync(modelConfigurationId);

    }



    protected async Task OnSendAsync(ChatComposerSendRequest request)

    {

        request.ModelConfigurationId = ModelConfigurationId;
        request.ReasoningEffort = _reasoningEffort;

        await OnSendMessage.InvokeAsync(request);

    }



    protected override void Dispose(bool disposing)

    {

        if (disposing && _subscribedState != null)

        {

            _subscribedState.StateChanged -= OnStateChanged;

            _subscribedState = null;

        }



        base.Dispose(disposing);

    }

}

