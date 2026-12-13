using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



/// <summary>

/// Corner circle hooshvare for pages that are not a document editor.

/// Idle state is a fixed sparkles launcher. Open state is a floating panel with

/// <see cref="ChatComposer"/> and <see cref="ChatMessageTimeline"/> via

/// <see cref="HooshvareChatPane"/>, or a host panel body.

/// Document editors use <see cref="HooshvareEditorBubble"/> instead.

/// </summary>

public partial class HooshvareChatWidget : AIHooshvarePublicComponentBase

{

    [Inject] private IJSRuntime WidgetJSRuntime { get; set; } = default!;

    [Parameter] public bool Open { get; set; }

    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    [Parameter] public string Title { get; set; } = string.Empty;

    [Parameter] public bool IsAvailable { get; set; } = true;

    [Parameter] public string? UnavailableMessage { get; set; }

    [Parameter] public string? ConfiguredWorkspaceName { get; set; }

    [Parameter] public RenderFragment? HeaderCaption { get; set; }

    [Parameter] public ChatMessengerState State { get; set; } = new();

    [Parameter] public Guid? ComposerSessionId { get; set; }

    [Parameter] public bool HasActiveConversation { get; set; }

    [Parameter] public string? ConversationTitle { get; set; }

    [Parameter] public bool ShowSessionStateControls { get; set; }

    [Parameter] public bool ShowPersistToggle { get; set; } = true;

    [Parameter] public bool PersistChatSession { get; set; }

    [Parameter] public EventCallback<bool> PersistChatSessionChanged { get; set; }

    [Parameter] public string? SessionContextSummary { get; set; }

    [Parameter] public IReadOnlyList<string> ShortcutPrompts { get; set; } = Array.Empty<string>();

    [Parameter] public string? HooshvareKey { get; set; }

    [Parameter] public EventCallback<string> OnShortcutSelected { get; set; }

    [Parameter] public EventCallback<ChatComposerSendRequest> OnSendMessage { get; set; }

    [Parameter] public RenderFragment? SessionControls { get; set; }

    [Parameter] public RenderFragment? PanelControls { get; set; }

    [Parameter] public RenderFragment? HeaderActions { get; set; }

    [Parameter] public RenderFragment? TimelineHeaderActions { get; set; }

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

    [Parameter] public RenderFragment? EmptyConversation { get; set; }

    [Parameter] public string? EmptyText { get; set; }

    [Parameter] public RenderFragment<ChatMessageDto>? MessageActions { get; set; }

    [Parameter] public Func<ChatMessageDto, Type?>? MessageContentTypeResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, Dictionary<string, object>>? MessageContentParametersResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, bool>? HideDefaultMessageBodyResolver { get; set; }

    [Parameter] public Func<ChatMessageDto, bool>? FullWidthMessageResolver { get; set; }

    [Parameter] public string? SignInUrl { get; set; }

    [Parameter] public bool RequireSessionForRichActions { get; set; } = true;

    [Parameter] public string? LauncherAriaLabel { get; set; }

    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// Replaces the default conversation pane. CMS hosts <c>CmsHooshvarePane</c> here.
    /// </summary>
    [Parameter] public RenderFragment? PanelBody { get; set; }

    /// <summary>
    /// Keeps the panel mounted while closed so a host can send a prompt before the circle opens.
    /// </summary>
    [Parameter] public bool KeepPanelMounted { get; set; }

    /// <summary>
    /// Draws the sparkles launcher when <see cref="IsAvailable"/> is false so the
    /// unavailable alert can be opened. Editors that pass <c>IsAvailable="false"</c>
    /// to hide the assistant leave this false.
    /// </summary>
    [Parameter] public bool ShowLauncherWhenUnavailable { get; set; }



    private ChatMessengerState? _subscribedState;

    private const string SafeAreaModulePath =
        "./_content/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/hooshvare-assistant-safe-area.js";

    private ElementReference _rootElement;

    private ElementReference _panelElement;

    private IJSObjectReference? _safeAreaModule;

    private DotNetObjectReference<HooshvareChatWidget>? _safeAreaRef;

    private bool _safeAreaBound;

    private bool _launcherSuppressed;

    private bool _focusLauncherAfterClose;

    private bool _fullScreenPromoted;

    private string LauncherCssClass => _launcherSuppressed
        ? "hooshvare-chat-widget__launcher hooshvare-chat-widget__launcher--suppressed"
        : "hooshvare-chat-widget__launcher";

    protected bool IsFullScreen { get; set; }

    protected bool ShowLauncher =>
        (IsAvailable || ShowLauncherWhenUnavailable) && !(Open && IsFullScreen);



    protected void ToggleFullScreen() => IsFullScreen = !IsFullScreen;



    protected override async Task OnAfterRenderAsync(bool firstRender)

    {

        await base.OnAfterRenderAsync(firstRender);

        await EnsureSafeAreaAsync();

        if (_focusLauncherAfterClose)
        {
            _focusLauncherAfterClose = false;
            await FocusLauncherAsync();
        }

        if (!Open || !IsFullScreen)

        {

            // Removing the popover attribute restores the panel to the page layer.

            _fullScreenPromoted = false;

            return;

        }



        if (!_fullScreenPromoted)

        {

            // The fixed main container is a stacking context. Use the existing

            // SufiBlazor top-layer helper without moving or remounting the chat.

            await WidgetJSRuntime.InvokeVoidAsync("SufiBlazor.popover.show", _panelElement);

            _fullScreenPromoted = true;

        }

    }



    protected string EffectiveTitle =>

        string.IsNullOrWhiteSpace(Title)

            ? ConversationTitle ?? L["Hooshvare:EditorConversation"]

            : Title;



    protected string EffectiveLauncherAriaLabel =>

        string.IsNullOrWhiteSpace(LauncherAriaLabel)

            ? L["Hooshvare:OpenWidget"]

            : LauncherAriaLabel;



    protected override void OnParametersSet()

    {

        if (!Open)

        {

            IsFullScreen = false;

        }

        SubscribeToState();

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



    protected Task ToggleAsync()

    {

        return SetOpenAsync(!Open);

    }



    protected Task CloseAsync()
    {
        _focusLauncherAfterClose = true;
        return SetOpenAsync(false);
    }

    protected async Task OnPanelKeyDown(KeyboardEventArgs args)
    {
        if (!AssistantLauncherFocus.IsDismissKey(args.Key))
        {
            return;
        }

        if (await NestedLayerHandledDismissAsync())
        {
            return;
        }

        await CloseAsync();
    }

    private async Task<bool> NestedLayerHandledDismissAsync()
    {
        if (_safeAreaModule == null)
        {
            return false;
        }

        try
        {
            return await _safeAreaModule.InvokeAsync<bool>("consumeNestedDismiss", _rootElement);
        }
        catch (Exception ex) when (ex is InvalidOperationException or JSDisconnectedException or JSException)
        {
            return false;
        }
    }

    [JSInvokable]
    public void SetLauncherSuppressed(bool suppressed)
    {
        if (_launcherSuppressed == suppressed)
        {
            return;
        }

        _launcherSuppressed = suppressed;
        try
        {
            _ = InvokeAsync(StateHasChanged);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
        {
        }
    }

    private async Task EnsureSafeAreaAsync()
    {
        if (_safeAreaBound || !ShowLauncher)
        {
            return;
        }

        try
        {
            _safeAreaModule = await WidgetJSRuntime.InvokeAsync<IJSObjectReference>("import", SafeAreaModulePath);
            _safeAreaRef = DotNetObjectReference.Create(this);
            await _safeAreaModule.InvokeVoidAsync("bind", _rootElement, _safeAreaRef);
            _safeAreaBound = true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or JSDisconnectedException or JSException)
        {
            await DisposeSafeAreaAsync();
        }
    }

    private async Task FocusLauncherAsync()
    {
        if (_safeAreaModule == null)
        {
            return;
        }

        try
        {
            await _safeAreaModule.InvokeVoidAsync("focusLauncher", _rootElement);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async ValueTask DisposeSafeAreaAsync()
    {
        var module = _safeAreaModule;
        _safeAreaModule = null;
        _safeAreaBound = false;
        if (module != null)
        {
            try
            {
                await module.InvokeVoidAsync("dispose", _rootElement);
            }
            catch (JSDisconnectedException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }

            try
            {
                await module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        _safeAreaRef?.Dispose();
        _safeAreaRef = null;
    }



    private async Task SetOpenAsync(bool open)

    {

        Open = open;

        if (!open)

        {

            IsFullScreen = false;

        }

        await OpenChanged.InvokeAsync(open);

    }



    protected override void Dispose(bool disposing)

    {

        if (disposing)
        {
            if (_subscribedState != null)
            {
                _subscribedState.StateChanged -= OnStateChanged;
                _subscribedState = null;
            }

            _ = DisposeSafeAreaAsync();
        }

        base.Dispose(disposing);

    }

}

