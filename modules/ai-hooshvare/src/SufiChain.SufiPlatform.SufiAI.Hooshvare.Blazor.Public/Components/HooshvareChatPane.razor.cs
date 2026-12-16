using Microsoft.AspNetCore.Components;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



/// <summary>

/// Shared hooshvare conversation column: session header, <see cref="ChatMessageTimeline"/>,

/// and <see cref="ChatComposer"/> with Hooshvare profile. Shortcut prompts render in

/// <see cref="ChatComposer.TrailingActions"/> next to send.

/// Hosted by <see cref="HooshvareChatWidget"/>. CMS hosts the same column through <c>CmsHooshvarePane</c>.

/// </summary>

public partial class HooshvareChatPane : AIHooshvarePublicComponentBase

{

    [Inject] private ILogger<HooshvareChatPane> ComponentLogger { get; set; } = default!;



    [Parameter] public ChatMessengerState State { get; set; } = new();

    [Parameter] public Guid? ComposerSessionId { get; set; }

    [Parameter] public bool HasActiveConversation { get; set; }

    [Parameter] public string? ConversationTitle { get; set; }

    [Parameter] public EventCallback<ChatComposerSendRequest> OnSendMessage { get; set; }

    [Parameter] public EventCallback<AnswerChatQuestionCardInput> OnAnswerQuestion { get; set; }

    [Parameter] public EventCallback OnStop { get; set; }

    [Parameter] public RenderFragment? TimelineHeaderActions { get; set; }

    [Parameter] public RenderFragment? ComposerToolbar { get; set; }

    [Parameter] public IReadOnlyList<string> ShortcutPrompts { get; set; } = Array.Empty<string>();

    [Parameter] public string? HooshvareKey { get; set; }

    [Parameter] public EventCallback<string> OnShortcutSelected { get; set; }

    [Parameter] public bool ShowSessionHeader { get; set; } = true;

    [Parameter] public Guid HooshvareId { get; set; }

    [Parameter] public Guid WorkspaceId { get; set; }

    [Parameter] public bool AllowUserModelSelection { get; set; }

    [Parameter] public bool AllowComposerEmoji { get; set; } = true;

    [Parameter] public bool AllowComposerAudio { get; set; }

    protected string? VoiceUnavailableHint
    {
        get
        {
            if (AllowComposerAudio && State.ComposerCapabilities?.CanRecordVoice == true)
            {
                return null;
            }

            return ComposerVoiceVisibility.UnavailableReasonKey(
                       hasTranscriptionRoute: true,
                       hasSelectedSession: ComposerSessionId.HasValue || HasActiveConversation,
                       composerAudioAllowed: AllowComposerAudio)
                   ?? ComposerVoiceVisibility.VoiceOffKey;
        }
    }

    [Parameter] public bool AllowComposerAttachment { get; set; }

    [Parameter] public Guid? ModelConfigurationId { get; set; }

    [Parameter] public EventCallback<Guid?> ModelConfigurationIdChanged { get; set; }

    [Parameter] public EventCallback<string?> ReasoningEffortChanged { get; set; }

    [Parameter] public HooshvareContextUsageDto? ContextUsage { get; set; }

    [Parameter] public bool ShowContextUsage { get; set; } = true;

    [Parameter] public EventCallback MessagesCleared { get; set; }

    [Parameter] public RenderFragment? EmptyConversation { get; set; }

    [Parameter] public string? EmptyText { get; set; }

    [Parameter] public RenderFragment<ChatMessageDto>? MessageActions { get; set; }

    [Parameter] public Func<ChatMessageDto, Type?>? MessageContentTypeResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, Dictionary<string, object>>? MessageContentParametersResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, bool>? HideDefaultMessageBodyResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, bool>? FullWidthMessageResolver { get; set; }

    [Parameter] public string? SignInUrl { get; set; }

    [Parameter] public bool RequireSessionForRichActions { get; set; } = true;

    [Parameter] public string? Class { get; set; }

    [Parameter] public ChatTimelineLayoutKind TimelineLayout { get; set; } = ChatTimelineLayoutKind.Auto;



    private IHooshvareContextUsageAppService HooshvareContextUsageAppService =>

        LazyGetRequiredService(ref _hooshvareContextUsageAppService);



    private IHooshvareContextUsageAppService? _hooshvareContextUsageAppService;

    private HooshvareContextUsageDto? _loadedUsage;

    private Guid? _loadedUsageSessionId;

    private bool _wasWaitingForAi;

    private RenderFragment? _composerToolbar;

    private HooshvareContextUsageDto? _fragmentUsage;

    private bool _fragmentShowUsage;

    private RenderFragment? _fragmentHostToolbar;

    private Guid _fragmentHooshvareId;

    private Guid _fragmentWorkspaceId;

    private bool _fragmentAllowSelection;

    private Guid? _fragmentModelConfigurationId;
    private string? _reasoningEffort;
    private AIModelRouteDto? _selectedRoute;

    private Guid? _fragmentComposerSessionId;



    protected bool IsComposerDisabled =>

        State.IsSendingMessage ||

        State.SelectedSession?.Status == ChatSessionStatus.Closed;



    private Task SelectShortcutAsync(string shortcut) => OnShortcutSelected.InvokeAsync(shortcut);



    protected HooshvareContextUsageDto? EffectiveContextUsage => ContextUsage ?? _loadedUsage;



    protected RenderFragment? EffectiveComposerToolbar => _composerToolbar;



    protected override async Task OnParametersSetAsync()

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



        RebuildComposerToolbar();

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



    private void RebuildComposerToolbar()

    {

        var usage = EffectiveContextUsage;

        var showUsage = ShowContextUsage && usage != null;



        if (ReferenceEquals(_fragmentUsage, usage) &&

            _fragmentShowUsage == showUsage &&

            ReferenceEquals(_fragmentHostToolbar, ComposerToolbar) &&

            _fragmentHooshvareId == HooshvareId &&

            _fragmentWorkspaceId == WorkspaceId &&

            _fragmentAllowSelection == AllowUserModelSelection &&

            _fragmentModelConfigurationId == ModelConfigurationId &&

            _fragmentComposerSessionId == ComposerSessionId)

        {

            return;

        }



        _fragmentUsage = usage;

        _fragmentShowUsage = showUsage;

        _fragmentHostToolbar = ComposerToolbar;

        _fragmentHooshvareId = HooshvareId;

        _fragmentWorkspaceId = WorkspaceId;

        _fragmentAllowSelection = AllowUserModelSelection;

        _fragmentModelConfigurationId = ModelConfigurationId;

        _fragmentComposerSessionId = ComposerSessionId;



        var showSelector = WorkspaceId != Guid.Empty &&
            (HooshvareId != Guid.Empty || AllowUserModelSelection);

        if (!showUsage && !showSelector && ComposerToolbar == null)

        {

            _composerToolbar = null;

            return;

        }



        var hostToolbar = ComposerToolbar;

        _composerToolbar = builder =>

        {

            if (WorkspaceId != Guid.Empty && (HooshvareId != Guid.Empty || AllowUserModelSelection))

            {

                builder.OpenComponent<HooshvareModelSelector>(0);

                builder.AddAttribute(1, nameof(HooshvareModelSelector.HooshvareId), HooshvareId);

                builder.AddAttribute(2, nameof(HooshvareModelSelector.WorkspaceId), WorkspaceId);

                builder.AddAttribute(3, nameof(HooshvareModelSelector.AllowUserModelSelection), AllowUserModelSelection);

                builder.AddAttribute(4, nameof(HooshvareModelSelector.SessionId), ComposerSessionId);

                builder.AddAttribute(5, nameof(HooshvareModelSelector.ModelConfigurationId), ModelConfigurationId);

                builder.AddAttribute(6, nameof(HooshvareModelSelector.ModelConfigurationIdChanged),

                    EventCallback.Factory.Create<Guid?>(this, OnModelConfigurationIdChangedAsync));

                builder.AddAttribute(7, nameof(HooshvareModelSelector.Disabled), IsComposerDisabled);

                builder.AddAttribute(8, nameof(HooshvareModelSelector.Compact), true);

                builder.AddAttribute(9, nameof(HooshvareModelSelector.ReasoningEffort), _reasoningEffort);

                builder.AddAttribute(10, nameof(HooshvareModelSelector.ReasoningEffortChanged),
                    EventCallback.Factory.Create<string?>(this, OnReasoningEffortChangedAsync));
                builder.AddAttribute(11, nameof(HooshvareModelSelector.RouteChanged),
                    EventCallback.Factory.Create<AIModelRouteDto?>(this, OnRouteChangedAsync));

                builder.CloseComponent();

            }



            if (showUsage)

            {

                builder.OpenComponent<HooshvareContextUsageToolbar>(20);

                builder.AddAttribute(21, nameof(HooshvareContextUsageToolbar.Usage), usage);

                builder.AddAttribute(22, nameof(HooshvareContextUsageToolbar.UsageChanged),

                    EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnLocalUsageChangedAsync));

                builder.AddAttribute(23, nameof(HooshvareContextUsageToolbar.MessagesCleared),

                    EventCallback.Factory.Create(this, OnMessagesClearedAsync));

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

        ComponentLogger.LogDebug(

            "Hooshvare pane received context usage update. SessionId={SessionId} UsedTokens={UsedTokens}",

            usage?.SessionId,

            usage?.UsedTokens);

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

    private Task OnReasoningEffortChangedAsync(string? reasoningEffort)
    {
        _reasoningEffort = reasoningEffort;
        return ReasoningEffortChanged.InvokeAsync(reasoningEffort);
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

}

