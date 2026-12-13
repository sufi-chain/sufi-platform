using Microsoft.AspNetCore.Components;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



/// <summary>

/// Collapsible side rail next to a document editor with two icon entries:

/// the hooshvare conversation timeline and the session details / context usage

/// panel. Send stays on <see cref="HooshvareEditorBubble"/>. There is a single

/// rail; the shell's own context rail is disabled. The timeline does not

/// require a persisted chat session.

/// </summary>

public partial class HooshvareEditorRail : AIHooshvarePublicComponentBase

{

    private const string DefaultPinStorageKey = "sufi-hooshvare-editor-rail-pinned";

    private const string ConversationView = "conversation";

    private const string DetailsView = "details";



    private string _activeView = ConversationView;

    private IReadOnlyList<ChatContextRailItem>? _railItems;

    private string? _railItemsTitle;

    private string? _railItemsDetailsLabel;



    [Inject] private ILogger<HooshvareEditorRail> ComponentLogger { get; set; } = default!;



    [Parameter] public string Title { get; set; } = string.Empty;

    [Parameter] public string? ConversationTitle { get; set; }

    [Parameter] public bool IsAvailable { get; set; } = true;

    [Parameter] public string? UnavailableMessage { get; set; }

    [Parameter] public string? ConfiguredWorkspaceName { get; set; }

    [Parameter] public ChatMessengerState State { get; set; } = new();

    [Parameter] public Guid? ComposerSessionId { get; set; }

    [Parameter] public bool Pinned { get; set; }

    [Parameter] public EventCallback<bool> PinnedChanged { get; set; }

    [Parameter] public bool ExpandOnHover { get; set; } = true;

    /// <summary>When false, the icon strip is omitted and the panel fills its parent, for a drawer.</summary>
    [Parameter] public bool ShowIconRail { get; set; } = true;

    [Parameter] public string? PinStorageKey { get; set; } = DefaultPinStorageKey;

    [Parameter] public string PanelWidth { get; set; } = "26rem";

    [Parameter] public EventCallback<ChatComposerSendRequest> OnSendMessage { get; set; }

    [Parameter] public RenderFragment? TimelineHeaderActions { get; set; }

    [Parameter] public Guid HooshvareId { get; set; }

    [Parameter] public Guid WorkspaceId { get; set; }

    [Parameter] public bool AllowUserModelSelection { get; set; }

    [Parameter] public Guid? ModelConfigurationId { get; set; }

    [Parameter] public EventCallback<Guid?> ModelConfigurationIdChanged { get; set; }

    [Parameter] public HooshvareContextUsageDto? ContextUsage { get; set; }

    [Parameter] public bool ShowContextUsage { get; set; } = true;

    [Parameter] public EventCallback MessagesCleared { get; set; }

    [Parameter] public RenderFragment? EmptyConversation { get; set; }

    [Parameter] public RenderFragment<ChatMessageDto>? MessageActions { get; set; }

    [Parameter] public Func<ChatMessageDto, Type?>? MessageContentTypeResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, Dictionary<string, object>>? MessageContentParametersResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, bool>? HideDefaultMessageBodyResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, bool>? FullWidthMessageResolver { get; set; }

    [Parameter] public string? SignInUrl { get; set; }

    [Parameter] public bool RequireSessionForRichActions { get; set; } = true;

    [Parameter] public string? Class { get; set; }



    protected bool HasConversation =>

        State.Messages.Count > 0 ||

        State.IsLoadingMessages ||

        State.IsWaitingForAiResponse;



    private IHooshvareContextUsageAppService HooshvareContextUsageAppService =>

        LazyGetRequiredService(ref _hooshvareContextUsageAppService);



    private IHooshvareContextUsageAppService? _hooshvareContextUsageAppService;

    private HooshvareContextUsageDto? _loadedUsage;

    private Guid? _loadedUsageSessionId;

    private bool _wasWaitingForAi;

    private RenderFragment? _contextPanel;

    private HooshvareContextUsageDto? _fragmentUsage;

    private bool _fragmentShowUsage;

    private ChatMessengerState? _subscribedState;



    protected HooshvareContextUsageDto? EffectiveContextUsage => ContextUsage ?? _loadedUsage;



    protected RenderFragment? EffectiveContextPanel => _contextPanel;



    protected string EffectiveTitle =>

        string.IsNullOrWhiteSpace(Title)

            ? ConversationTitle ?? L["Hooshvare:EditorConversation"]

            : Title;



    protected bool IsDetailsView => _activeView == DetailsView;



    protected string ActivePanelTitle => IsDetailsView ? DetailsLabel : EffectiveTitle;



    private string DetailsLabel => L["Hooshvare:ContextUsage"];



    /// <summary>Rail entries; rebuilt only when the localized labels change so the list identity stays stable.</summary>

    protected IReadOnlyList<ChatContextRailItem> RailItems

    {

        get

        {

            var title = EffectiveTitle;

            var details = DetailsLabel;

            if (_railItems == null ||

                !string.Equals(_railItemsTitle, title, StringComparison.Ordinal) ||

                !string.Equals(_railItemsDetailsLabel, details, StringComparison.Ordinal))

            {

                _railItemsTitle = title;

                _railItemsDetailsLabel = details;

                _railItems = new[]

                {

                    new ChatContextRailItem(ConversationView, "sparkles", title),

                    new ChatContextRailItem(DetailsView, "activity", details),

                };

            }



            return _railItems;

        }

    }



    private void OnActiveViewChanged(string key)

    {

        _activeView = key == DetailsView ? DetailsView : ConversationView;

    }



    protected override async Task OnParametersSetAsync()

    {

        SubscribeToState();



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



        RebuildFragments();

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

        _ = InvokeAsync(StateHasChanged);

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



    private void RebuildFragments()

    {

        var usage = EffectiveContextUsage;

        var showUsage = ShowContextUsage && usage != null;



        if (ReferenceEquals(_fragmentUsage, usage) && _fragmentShowUsage == showUsage)

        {

            return;

        }



        _fragmentUsage = usage;

        _fragmentShowUsage = showUsage;



        if (showUsage)

        {

            _contextPanel = builder =>

            {

                builder.OpenComponent<HooshvareContextUsagePanel>(0);

                builder.AddAttribute(1, nameof(HooshvareContextUsagePanel.Usage), usage);

                builder.AddAttribute(2, nameof(HooshvareContextUsagePanel.UsageChanged),

                    EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnLocalUsageChangedAsync));

                builder.AddAttribute(3, nameof(HooshvareContextUsagePanel.MessagesCleared),

                    EventCallback.Factory.Create(this, OnMessagesClearedAsync));

                builder.CloseComponent();

            };

        }

        else

        {

            _contextPanel = null;

        }

    }



    private Task OnLocalUsageChangedAsync(HooshvareContextUsageDto? usage)

    {

        ComponentLogger.LogDebug(

            "Hooshvare editor rail received context usage update. SessionId={SessionId} UsedTokens={UsedTokens}",

            usage?.SessionId,

            usage?.UsedTokens);

        if (ContextUsage != null)

        {

            return Task.CompletedTask;

        }



        _loadedUsage = usage;

        _fragmentUsage = null;

        RebuildFragments();

        return InvokeAsync(StateHasChanged);

    }



    private async Task OnMessagesClearedAsync()

    {

        State.ClearMessages();

        await MessagesCleared.InvokeAsync();

        await InvokeAsync(StateHasChanged);

    }



    private Task OnPinnedChangedAsync(bool pinned)

    {

        Pinned = pinned;

        return PinnedChanged.InvokeAsync(pinned);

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

