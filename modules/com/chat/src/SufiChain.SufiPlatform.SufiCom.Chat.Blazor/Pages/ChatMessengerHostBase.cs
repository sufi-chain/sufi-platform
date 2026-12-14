using System.Globalization;

using Microsoft.AspNetCore.Components;

using Microsoft.AspNetCore.Components.Rendering;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Features;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

using SufiChain.SufiPlatform.SufiCom.Chat.Integration;

using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

using SufiChain.SufiPlatform.Features;



namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages;



/// <summary>

/// Shared messenger page logic for user and operator inbox pages.

/// </summary>

public abstract class ChatMessengerHostBase : ChatComponentBase, IAsyncDisposable

{

    [Inject]

    protected IChatSessionAppService SessionAppService { get; set; } = default!;



    [Inject]

    protected IChatMessageAppService MessageAppService { get; set; } = default!;

    [Inject]

    protected IChatQuestionCardAppService QuestionCardAppService { get; set; } = default!;



    [Inject]

    protected IChatAssistantAvailabilityAppService AssistantAvailabilityAppService { get; set; } = default!;



    [Inject]

    protected IChatAssistantWorkspaceResolver AssistantWorkspaceResolver { get; set; } = default!;



    [Inject]

    protected ChatMessengerState MessengerState { get; set; } = default!;



    [Inject]

    protected IChatHubClientService HubClientService { get; set; } = default!;



    [Inject]

    protected IFeatureChecker FeatureChecker { get; set; } = default!;



    [Inject]

    protected NavigationManager NavigationManager { get; set; } = default!;



    [Inject]

    protected IChatComposerCapabilitiesAppService ComposerCapabilitiesAppService { get; set; } = default!;



    protected IHooshvareContextUsageAppService HooshvareContextUsageAppService =>

        LazyGetRequiredService(ref _hooshvareContextUsageAppService);



    private IHooshvareContextUsageAppService? _hooshvareContextUsageAppService;

    private HooshvareContextUsageDto? _hooshvareContextUsage;

    private readonly RenderFragment _composerToolbar;

    private readonly RenderFragment _composerShortcuts;

    private RenderFragment? _contextPanel;

    private Guid _selectorHooshvareId;

    private string? _selectorHooshvareKey;

    private IReadOnlyList<string> _shortcutPrompts = Array.Empty<string>();

    private bool _canManageShortcuts;

    private Guid _selectorWorkspaceId;

    private Guid? _selectorSessionId;

    private bool _allowUserModelSelection;

    private bool _allowComposerEmoji = true;

    private bool _allowComposerAudio;

    private bool _allowComposerAttachment;

    private bool _allowComposerContext;

    private Guid? _modelConfigurationId;

    private string? _reasoningEffort;

    private AIModelRouteDto? _selectedRoute;

    protected bool? RouteAcceptsImage =>
        _selectedRoute == null ? null : _selectedRoute.AcceptsImageInput == true;

    protected bool? RouteAcceptsFile =>
        _selectedRoute == null ? null : _selectedRoute.AcceptsFileInput == true;



    protected ChatMessengerHostBase()

    {

        _composerToolbar = RenderComposerToolbar;

        _composerShortcuts = RenderComposerShortcuts;

    }



    [Parameter]

    public Guid? RouteAssistantId { get; set; }



    [Parameter]

    [SupplyParameterFromQuery(Name = "assistantId")]

    public Guid? AssistantId { get; set; }



    [Parameter]

    [SupplyParameterFromQuery(Name = "assistant")]

    public string? Assistant { get; set; }

    [Parameter]

    [SupplyParameterFromQuery(Name = "agentKey")]

    public string? AgentKey { get; set; }



    [Parameter]

    [SupplyParameterFromQuery(Name = "session")]

    public Guid? SessionQuery { get; set; }



    protected ChatAssistantAvailabilityDto? AssistantAvailability { get; set; }



    protected bool ShowStartAiChat =>

        AssistantAvailability?.IsAvailable == true;



    protected IReadOnlyList<ChatAssistantPickerOptionDto> AssistantPickerOptions =>

        (IReadOnlyList<ChatAssistantPickerOptionDto>?)AssistantAvailability?.Assistants

        ?? Array.Empty<ChatAssistantPickerOptionDto>();



    protected string? AssistantUnavailableMessageKey =>

        AssistantAvailability?.IsAvailable == false

            ? AssistantAvailability.MessageKey ?? "Chat:AiUnavailable"

            : null;



    protected bool IsNewDirectMessageDialogOpen { get; set; }



    protected bool IsNewGroupDialogOpen { get; set; }



    protected bool CanCreateDirectMessages { get; set; }



    protected bool CanCreateGroups { get; set; }



    protected Guid? ActiveHubSessionId { get; set; }



    protected bool IsRenameDialogOpen { get; set; }



    protected string RenameTitleDraft { get; set; } = string.Empty;



    protected bool CanManageSelectedAssistantSession =>

        MessengerState.SelectedSession?.ConversationKind == ConversationKind.Assistant;



    protected bool AllowRenameSelectedSession => CanManageSelectedAssistantSession;



    protected bool AllowCloseSelectedSession =>

        CanManageSelectedAssistantSession &&

        MessengerState.SelectedSession?.Status == ChatSessionStatus.Open;



    protected bool AllowDeleteSelectedSession =>

        MessengerState.SelectedSession != null &&

        CurrentUser.Id.HasValue &&

        MessengerState.SelectedSession.CreatorId == CurrentUser.Id;



    protected bool AllowNewAssistantSession =>

        CanManageSelectedAssistantSession && ShowStartAiChat;



    private readonly SemaphoreSlim _sessionSelectionLock = new(1, 1);

    private CancellationTokenSource? _aiResponseTimeoutCts;

    private ChatComposerSendRequest? _lastAiSendRequest;



    protected static class LoadingKeys

    {

        public const string LoadSessions = "load-sessions";

        public const string LoadMessages = "load-messages";

        public const string SendMessage = "send-message";

        public const string StartAiChat = "start-ai-chat";

        public const string CloseSession = "close-session";

        public const string DeleteSession = "delete-session";

        public const string RenameSession = "rename-session";

    }



    protected override async Task OnInitializedAsync()

    {

        Logger.LogInformation("[CHAT DEBUG] ChatMessengerHostBase.OnInitializedAsync starting...");

        _canManageShortcuts = await IsGrantedAsync(AIHooshvarePermissions.Use);



        // ChatMessengerState is scoped to the Blazor Server circuit and is shared with other

        // pages (e.g. the Calendar hooshvare page). Reset it on init so a previous page's

        // selected assistant session, messages, and drafts never leak into the inbox.

        MessengerState.Reset();

        MessengerState.RetryAiResponseAsync = RetryAiResponseAsync;

        MessengerState.StateChanged += OnMessengerStateChanged;



       HubClientService.MessageReceived += OnMessageReceivedAsync;

       HubClientService.SessionUpdated += OnSessionUpdatedAsync;

       HubClientService.UsageLimitExceeded += OnUsageLimitExceededAsync;

        HubClientService.AssistantProgress += OnAssistantProgressAsync;

        HubClientService.Reconnected += OnHubReconnectedAsync;

       Logger.LogInformation("[CHAT DEBUG] SignalR event handlers registered");



        CanCreateDirectMessages = await FeatureChecker.IsEnabledAsync(ChatFeatures.Enable);

        CanCreateGroups = await FeatureChecker.IsEnabledAsync(ChatFeatures.Enable);



        Logger.LogInformation("[CHAT DEBUG] Loading assistant availability...");

        await LoadAssistantAvailabilityAsync();

        Logger.LogInformation("[CHAT DEBUG] Assistant availability loaded. IsAvailable={IsAvailable}", 

            AssistantAvailability?.IsAvailable);

        

        Logger.LogInformation("[CHAT DEBUG] Loading sessions...");

        await LoadSessionsAsync();



        _inboxReady = true;

        await EnsureStartupAssistantAsync();

        await EnsureSessionQueryAsync();



        Logger.LogInformation("[CHAT DEBUG] OnInitializedAsync complete");

    }



    protected abstract Task LoadSessionsAsync();



    protected virtual async Task LoadAssistantAvailabilityAsync()

    {

        AssistantAvailability = await AssistantAvailabilityAppService.GetAsync();

    }



    protected virtual async Task OnSessionSelectedAsync(Guid sessionId)

    {

        await _sessionSelectionLock.WaitAsync(ComponentCancellationToken);

        try

        {

            await ExecuteWithLoadingAsync(async () =>

            {

                MessengerState.SelectedSessionId = sessionId;

                MessengerState.SelectSession(sessionId);

                WriteSessionQuery(sessionId);

                if (ActiveHubSessionId.HasValue && ActiveHubSessionId != sessionId)

                {

                    await HubClientService.LeaveSessionAsync(ActiveHubSessionId.Value);

                }



                MessengerState.SelectedSession = await SessionAppService.GetAsync(sessionId);



                await LoadMessagesAsync(sessionId);

                await LoadComposerCapabilitiesAsync(sessionId);

                await LoadHooshvareContextUsageAsync();

                try

                {

                    await HubClientService.EnsureConnectedAsync();

                    if (await HubClientService.JoinSessionAsync(sessionId))

                    {

                        ActiveHubSessionId = sessionId;

                    }

                }

                catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)

                {

                    Logger.LogWarning(exception, "Chat hub did not connect. Session {SessionId} stays open.", sessionId);

                }

                MessengerState.NotifyStateChanged();

            }, LoadingKeys.LoadMessages);

        }

        finally

        {

            _sessionSelectionLock.Release();

        }

    }



    protected virtual async Task LoadMessagesAsync(Guid sessionId)

    {

        MessengerState.IsLoadingMessages = true;

        MessengerState.NotifyStateChanged();



        try

        {

            var result = await MessageAppService.GetListAsync(new GetChatMessageListInput

            {

                SessionId = sessionId,

                MaxResultCount = 200,

                SkipCount = 0,

                Sorting = "CreationTime"

            });



            if (MessengerState.SelectedSessionId != sessionId)

            {

                Logger.LogInformation(

                    "Skipped stale transcript load. RequestedSessionId={RequestedSessionId} SelectedSessionId={SelectedSessionId} IncomingCount={IncomingCount}",

                    sessionId,

                    MessengerState.SelectedSessionId,

                    result.Items?.Count ?? 0);

                return;

            }



            var incoming = result.Items ?? Array.Empty<ChatMessageDto>();

            if (incoming.Count == 0 &&

                MessengerState.Messages.Count > 0 &&

                MessengerState.IsWaitingForAiResponse)

            {

                Logger.LogWarning(

                    "Skipped empty transcript replace while waiting for AI. SessionId={SessionId} LocalCount={LocalCount}",

                    sessionId,

                    MessengerState.Messages.Count);

                return;

            }



            Logger.LogInformation(

                "[CHAT DEBUG] Loaded transcript. SessionId={SessionId} Count={Count}",

                sessionId,

                incoming.Count);

            MessengerState.ReplaceMessages(incoming);

        }

        finally

        {

            if (MessengerState.SelectedSessionId == sessionId)

            {

                MessengerState.IsLoadingMessages = false;

                MessengerState.NotifyStateChanged();

            }

        }

    }



    protected virtual async Task LoadComposerCapabilitiesAsync(Guid sessionId)

    {

        MessengerState.ComposerCapabilities = await ComposerCapabilitiesAppService.GetAsync(sessionId);

        MessengerState.NotifyStateChanged();

    }



    /// <summary>

    /// Stable composer overflow fragment so ChatComposer does not remount on every keystroke.

    /// The delegate is assigned once and reads current selector/usage fields on each render.

    /// </summary>

    protected RenderFragment? ComposerToolbarFragment =>

        HasComposerOverflowContent ? _composerToolbar : null;



    /// <summary>
    /// Shortcut prompts sit next to send. Shown only for an assistant conversation.
    /// </summary>
    protected RenderFragment? ComposerShortcutFragment =>

        _selectorHooshvareId != Guid.Empty ? _composerShortcuts : null;



    private bool HasComposerOverflowContent =>

        _selectorHooshvareId != Guid.Empty || (_allowComposerContext && _hooshvareContextUsage != null);



    protected bool HideComposerEmoji =>

        _selectorHooshvareId != Guid.Empty && !_allowComposerEmoji;



    protected bool HideComposerVoice =>

        _selectorHooshvareId != Guid.Empty && !_allowComposerAudio;



    protected bool HideComposerAttachments =>

        _selectorHooshvareId != Guid.Empty && !_allowComposerAttachment;



    private bool IsComposerOverflowDisabled =>

        MessengerState.IsSendingMessage ||

        MessengerState.SelectedSession?.Status == ChatSessionStatus.Closed;



    /// <summary>

    /// Stable side-panel fragment for context usage details.

    /// </summary>

    protected RenderFragment? ContextPanelFragment => _contextPanel;



    protected virtual async Task LoadHooshvareContextUsageAsync()

    {

        var session = MessengerState.SelectedSession;

        // Assistant chats may only have AssistantWorkspaceName / AssistantId populated

        // (workspace id can be null until resolved). Still attempt usage load — the API

        // returns null when no HooshvareContextSession row exists yet.

        if (session is null || session.ConversationKind != ConversationKind.Assistant)

        {

            ClearHooshvareModelSelection();

            SetHooshvareContextUsage(null);

            return;

        }



        LoadHooshvareModelSelection(session);



        if (!_allowComposerContext)

        {

            SetHooshvareContextUsage(null);

            return;

        }



        try

        {

            var contextSession = await HooshvareContextUsageAppService.GetSessionUsageAsync(session.Id);

            SetHooshvareContextUsage(contextSession?.Usage);

        }

        catch (Exception ex)

        {

            Logger.LogDebug(ex, "Hooshvare context usage unavailable for session {SessionId}", session.Id);

            SetHooshvareContextUsage(null);

        }

    }



    private void LoadHooshvareModelSelection(ChatSessionDto session)

    {

        if (session.AssistantId is not Guid hooshvareId || hooshvareId == Guid.Empty)

        {

            ClearHooshvareModelSelection();

            return;

        }



        if (_selectorSessionId != session.Id)

        {

            _modelConfigurationId = null;

        }



        var option = AssistantPickerOptions.FirstOrDefault(item => item.Id == hooshvareId);

        var workspaceId = session.AssistantWorkspaceId

                          ?? (option != null && option.WorkspaceId != Guid.Empty ? option.WorkspaceId : Guid.Empty);

        _selectorHooshvareId = hooshvareId;

        _selectorHooshvareKey = option?.Key;

        _shortcutPrompts = ResolveShortcutPrompts(option?.ShortcutPromptsJson);

        _selectorWorkspaceId = workspaceId;

        _selectorSessionId = session.Id;

        _allowUserModelSelection = option?.AllowUserModelSelection == true;

        _allowComposerEmoji = option?.AllowComposerEmoji ?? true;

        _allowComposerAudio = option?.AllowComposerAudio == true;

        _allowComposerAttachment = option?.AllowComposerAttachment == true;

        _allowComposerContext = option?.AllowComposerContext == true;

    }



    private void ClearHooshvareModelSelection()

    {

        _selectorHooshvareId = Guid.Empty;

        _selectorHooshvareKey = null;

        _shortcutPrompts = Array.Empty<string>();

        _selectorWorkspaceId = Guid.Empty;

        _selectorSessionId = null;

        _allowUserModelSelection = false;

        _allowComposerEmoji = true;

        _allowComposerAudio = false;

        _allowComposerAttachment = false;

        _allowComposerContext = false;

        _modelConfigurationId = null;

    }



    private void SetHooshvareContextUsage(HooshvareContextUsageDto? usage)

    {

        _hooshvareContextUsage = usage;

        RebuildContextPanel();

    }



    private void RenderComposerToolbar(RenderTreeBuilder builder)

    {

        if (_selectorHooshvareId != Guid.Empty)

        {

            builder.OpenComponent<HooshvareModelSelector>(0);

            builder.AddAttribute(1, nameof(HooshvareModelSelector.HooshvareId), _selectorHooshvareId);

            builder.AddAttribute(2, nameof(HooshvareModelSelector.WorkspaceId), _selectorWorkspaceId);

            builder.AddAttribute(3, nameof(HooshvareModelSelector.AllowUserModelSelection), _allowUserModelSelection);

            builder.AddAttribute(4, nameof(HooshvareModelSelector.SessionId), _selectorSessionId);

            builder.AddAttribute(5, nameof(HooshvareModelSelector.ModelConfigurationId), _modelConfigurationId);

            builder.AddAttribute(6, nameof(HooshvareModelSelector.ModelConfigurationIdChanged),

                EventCallback.Factory.Create<Guid?>(this, OnModelConfigurationIdChangedAsync));

            builder.AddAttribute(7, nameof(HooshvareModelSelector.Disabled), IsComposerOverflowDisabled);

            builder.AddAttribute(8, nameof(HooshvareModelSelector.Compact), true);

            builder.AddAttribute(9, nameof(HooshvareModelSelector.ReasoningEffort), _reasoningEffort);

            builder.AddAttribute(10, nameof(HooshvareModelSelector.ReasoningEffortChanged),
                EventCallback.Factory.Create<string?>(this, OnReasoningEffortChangedAsync));

            builder.AddAttribute(11, nameof(HooshvareModelSelector.RouteChanged),
                EventCallback.Factory.Create<AIModelRouteDto?>(this, OnRouteChangedAsync));

            builder.CloseComponent();

        }



        if (_allowComposerContext && _hooshvareContextUsage != null)

        {

            builder.OpenComponent<HooshvareContextUsageToolbar>(20);

            builder.AddAttribute(21, nameof(HooshvareContextUsageToolbar.Usage), _hooshvareContextUsage);

            builder.AddAttribute(22, nameof(HooshvareContextUsageToolbar.UsageChanged),

                EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnContextUsageChangedAsync));

            builder.AddAttribute(23, nameof(HooshvareContextUsageToolbar.MessagesCleared),

                EventCallback.Factory.Create(this, OnMessagesClearedAsync));

            builder.CloseComponent();

        }

    }



    private void RenderComposerShortcuts(RenderTreeBuilder builder)

    {

        builder.OpenComponent<HooshvareComposerShortcutMenu>(0);

        builder.AddAttribute(1, nameof(HooshvareComposerShortcutMenu.Shortcuts), _shortcutPrompts);

        builder.AddAttribute(2, nameof(HooshvareComposerShortcutMenu.HooshvareKey),

            _canManageShortcuts ? _selectorHooshvareKey : null);

        builder.AddAttribute(3, nameof(HooshvareComposerShortcutMenu.Disabled), IsComposerOverflowDisabled);

        builder.AddAttribute(4, nameof(HooshvareComposerShortcutMenu.OnSelected),

            EventCallback.Factory.Create<string>(this, OnShortcutSelectedAsync));

        builder.CloseComponent();

    }



    private Task OnShortcutSelectedAsync(string shortcut)

    {

        if (string.IsNullOrWhiteSpace(shortcut))

        {

            return Task.CompletedTask;

        }



        MessengerState.DraftMessage = $"{shortcut.Trim()}: ";

        MessengerState.NotifyStateChanged();

        return Task.CompletedTask;

    }



    private IReadOnlyList<string> ResolveShortcutPrompts(string? shortcutPromptsJson)

    {

        return HooshvareShortcutPromptsDocument

            .Resolve(shortcutPromptsJson, CultureInfo.CurrentUICulture.Name, StringLocalizerFactory)

            .Where(item => !string.IsNullOrWhiteSpace(item))

            .Select(item => item.Trim())

            .Distinct(StringComparer.Ordinal)

            .ToList();

    }



    private void RebuildContextPanel()

    {

        if (_hooshvareContextUsage == null)

        {

            _contextPanel = null;

            return;

        }



        var usage = _hooshvareContextUsage;

        _contextPanel = builder =>

        {

            builder.OpenComponent<HooshvareContextUsagePanel>(0);

            builder.AddAttribute(1, nameof(HooshvareContextUsagePanel.Usage), usage);

            builder.AddAttribute(2, nameof(HooshvareContextUsagePanel.UsageChanged),

                EventCallback.Factory.Create<HooshvareContextUsageDto?>(this, OnContextUsageChangedAsync));

            builder.AddAttribute(3, nameof(HooshvareContextUsagePanel.MessagesCleared),

                EventCallback.Factory.Create(this, OnMessagesClearedAsync));

            builder.CloseComponent();

        };

    }



    private Task OnRouteChangedAsync(AIModelRouteDto? route)
    {
        _selectedRoute = route;
        return Task.CompletedTask;
    }

    private Task OnModelConfigurationIdChangedAsync(Guid? modelConfigurationId)

    {

        _modelConfigurationId = modelConfigurationId;

        return Task.CompletedTask;

    }

    private Task OnReasoningEffortChangedAsync(string? reasoningEffort)
    {
        _reasoningEffort = reasoningEffort;
        return Task.CompletedTask;

    }



    private Task OnContextUsageChangedAsync(HooshvareContextUsageDto? usage)

    {

        Logger.LogInformation(

            "Chat messenger received context usage update. SessionId={SessionId} UsedTokens={UsedTokens}",

            usage?.SessionId,

            usage?.UsedTokens);

        SetHooshvareContextUsage(usage);

        return InvokeAsync(StateHasChanged);

    }



    private async Task OnMessagesClearedAsync()

    {

        Logger.LogInformation(

            "Chat messenger messages-cleared callback started. SessionId={SessionId}",

            MessengerState.SelectedSessionId);

        if (MessengerState.SelectedSessionId is Guid sessionId)

        {

            await LoadMessagesAsync(sessionId);

            Logger.LogInformation(

                "Chat messenger transcript reload completed. SessionId={SessionId} MessageCount={MessageCount}",

                sessionId,

                MessengerState.Messages.Count);

        }

        else

        {

            MessengerState.ClearMessages();

            MessengerState.NotifyStateChanged();

            Logger.LogWarning("Chat messenger cleared local messages because no session was selected.");

        }



        await InvokeAsync(StateHasChanged);

        Logger.LogDebug("Chat messenger messages-cleared callback finished. SessionId={SessionId}", MessengerState.SelectedSessionId);

    }



    protected virtual async Task OnSendMessageAsync(ChatComposerSendRequest request)

    {

        if (!MessengerState.SelectedSessionId.HasValue)

        {

            return;

        }



        var hasContent = !string.IsNullOrWhiteSpace(request.Body) ||

                         request.AttachmentFileIds.Count > 0 ||

                         request.Metadata?.ContentKind == ChatMessageContentKind.Location;



        if (!hasContent)

        {

            return;

        }



        var isAiConversation = MessengerState.SelectedSession?.ConversationKind == ConversationKind.Assistant;

        Logger.LogInformation("[CHAT DEBUG] OnSendMessageAsync called. SessionId={SessionId}, IsAiConversation={IsAi}",

            MessengerState.SelectedSessionId, isAiConversation);



        ChatMessageDto? localVisitorTurn = null;



        try

        {

            MessengerState.IsSendingMessage = true;



            if (isAiConversation)

            {

                Logger.LogInformation("[CHAT DEBUG] Setting IsWaitingForAiResponse=true before sending AI message");

                _lastAiSendRequest = request;

                MessengerState.BeginAssistantTurn();

                await StartAiResponseTimeoutAsync();

                if (MessengerState.SelectedSessionId is Guid sessionId)

                {

                    localVisitorTurn = MessengerState.BeginLocalVisitorTurn(

                        request.Body.Trim(),

                        sessionId,

                        CurrentUser.Id);

                }

            }



            MessengerState.NotifyStateChanged();

            await InvokeAsync(StateHasChanged);



            Logger.LogInformation("[CHAT DEBUG] Sending message to backend...");

            var sent = await MessageAppService.SendAsync(BuildSendInput(request));

            Logger.LogInformation("[CHAT DEBUG] Message sent successfully. MessageId={MessageId}", sent.Id);



            if (localVisitorTurn != null)

            {

                MessengerState.ConfirmLocalVisitorTurn(localVisitorTurn, sent);

            }

            else

            {

                MessengerState.AddMessageIfMissing(sent);

            }



            MessengerState.ClearDraft();

            MessengerState.ClearSignupRequired();

            MessengerState.NotifyStateChanged();

        }

        catch (Exception ex)

        {

            if (isAiConversation)

            {

                CancelAiResponseTimeout();

                MessengerState.CancelAssistantTurn();

            }



            Logger.LogException(ex);

            await Notify.ErrorAsync(L["Chat:MessageSendFailed"], L["Error"]);

        }

        finally

        {

            MessengerState.IsSendingMessage = false;

            MessengerState.NotifyStateChanged();

            await InvokeAsync(StateHasChanged);

        }

    }



    protected virtual async Task StartAiResponseTimeoutAsync()

    {

        CancelAiResponseTimeout();

        var waitSeconds = AssistantAvailability?.ResponseWaitSeconds > 0

            ? AssistantAvailability.ResponseWaitSeconds

            : ChatAiResponseWait.DefaultSeconds;

        var timeout = TimeSpan.FromSeconds(waitSeconds);

        _aiResponseTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ComponentCancellationToken);

        var token = _aiResponseTimeoutCts.Token;

        _ = WaitForAiResponseTimeoutAsync(timeout, token);

    }



    protected virtual async Task WaitForAiResponseTimeoutAsync(TimeSpan timeout, CancellationToken cancellationToken)

    {

        try

        {

            await Task.Delay(timeout, cancellationToken);

            if (cancellationToken.IsCancellationRequested || !MessengerState.IsWaitingForAiResponse)

            {

                return;

            }



            // 9.4 (sufi-chain#340): hint only. The turn keeps running, and ApplyIncomingMessage
            // clears this state when the late reply arrives.
            Logger.LogWarning(

                "AI assistant produced no reply within {TimeoutSeconds} seconds. Showing the still-working hint.",

                timeout.TotalSeconds);

            MessengerState.ReleaseAfterMissedReply();

            await InvokeAsync(StateHasChanged);

        }

        catch (OperationCanceledException)

        {

            // Expected when the reply arrives, a new send starts, or the component is disposed.

        }

    }



    protected virtual Task RetryAiResponseAsync()

    {

        if (_lastAiSendRequest == null || !MessengerState.SelectedSessionId.HasValue)

        {

            return Task.CompletedTask;

        }



        return OnSendMessageAsync(_lastAiSendRequest);

    }



    protected virtual void CancelAiResponseTimeout()

    {

        if (_aiResponseTimeoutCts is null)

        {

            return;

        }



        try

        {

            _aiResponseTimeoutCts.Cancel();

        }

        catch (ObjectDisposedException)

        {

            // Already disposed.

        }



        _aiResponseTimeoutCts.Dispose();

        _aiResponseTimeoutCts = null;

    }



    protected virtual SendChatMessageInput BuildSendInput(ChatComposerSendRequest request)

    {

        return new SendChatMessageInput

        {

            SessionId = MessengerState.SelectedSessionId!.Value,

            Body = request.Body.Trim(),

            SenderKind = ChatMessageSenderKind.Visitor,

            SenderUserId = CurrentUser.Id,

            AccessMode = AccessMode.PublicAuthenticated,

            Metadata = request.Metadata,

            AttachmentFileIds = request.AttachmentFileIds,

            ModelConfigurationId = request.ModelConfigurationId ?? _modelConfigurationId,
            ReasoningEffort = request.ReasoningEffort ?? _reasoningEffort

        };

    }



    protected virtual async Task AnswerQuestionCardAsync(AnswerChatQuestionCardInput input)

    {

        if (input == null || !MessengerState.SelectedSessionId.HasValue)

        {

            return;

        }



        await QuestionCardAppService.AnswerAsync(input);

        await LoadMessagesAsync(MessengerState.SelectedSessionId.Value);

    }

    protected virtual Task StartAiChatAsync()

    {

        return StartAssistantChatAsync(null);

    }



    protected virtual async Task StartAssistantChatAsync(Guid? assistantId)

    {

        if (!ShowStartAiChat)

        {

            return;

        }



        if (!assistantId.HasValue || assistantId.Value == Guid.Empty)

        {

            assistantId = AssistantPickerOptions.FirstOrDefault(item => item.IsDefault)?.Id

                          ?? AssistantPickerOptions.FirstOrDefault()?.Id;

        }



        if (!assistantId.HasValue ||

            AssistantPickerOptions.All(item => item.Id != assistantId.Value))

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var workspace = await AssistantWorkspaceResolver.ResolveAsync(

                new ChatAssistantWorkspaceResolveContext

                {

                    AccessMode = AccessMode.PublicAuthenticated,

                    ConversationKind = ConversationKind.Assistant,

                    AssistantId = assistantId

                });



            var sessionTitle = ResolveAssistantSessionTitle(assistantId);

            var createInput = new CreateChatSessionInput

            {

                Title = sessionTitle,

                AccessMode = AccessMode.PublicAuthenticated,

                ConversationKind = ConversationKind.Assistant,

                ChannelOrigin = ChannelOrigin.Web,

                AssistantWorkspaceId = workspace.WorkspaceId,

                AssistantWorkspaceName = workspace.WorkspaceName,

                AssistantId = assistantId,

                Origin = ChatSessionOrigin.Default

            };



            if (CurrentUser.Id.HasValue)

            {

                createInput.Participants.Add(new AddChatParticipantInput

                {

                    UserId = CurrentUser.Id,

                    ParticipantKind = ChatMessageSenderKind.Visitor

                });

            }



            var session = await SessionAppService.CreateAsync(createInput);

            Logger.LogInformation("[CHAT DEBUG] AI session created successfully. SessionId={SessionId}, Title={Title}",

                session.Id, session.Title);



            var listDto = new ChatSessionListDto

            {

                Id = session.Id,

                TenantId = session.TenantId,

                Title = session.Title,

                AccessMode = session.AccessMode,

                ConversationKind = session.ConversationKind,

                ChannelOrigin = session.ChannelOrigin,

                Status = session.Status,

                AssistantWorkspaceId = session.AssistantWorkspaceId,

                AssistantWorkspaceName = session.AssistantWorkspaceName,

                AssistantId = session.AssistantId,

                IsExternallyOrchestrated = session.IsExternallyOrchestrated,

                Origin = session.Origin,

                LastMessageTime = session.LastMessageTime,

                ParticipantCount = session.Participants.Count,

                CreationTime = session.CreationTime

            };

            MessengerState.Sessions.Insert(0, listDto);

            MessengerState.NotifyStateChanged();



            Logger.LogInformation("[CHAT DEBUG] Calling OnSessionSelectedAsync. SessionId={SessionId}", session.Id);

            await OnSessionSelectedAsync(session.Id);

        }, LoadingKeys.StartAiChat);

    }



    protected virtual string ResolveAssistantSessionTitle(Guid? assistantId)

    {

        if (assistantId.HasValue && assistantId.Value != Guid.Empty)

        {

            var assistant = AssistantPickerOptions.FirstOrDefault(item => item.Id == assistantId.Value);



            if (!string.IsNullOrWhiteSpace(assistant?.DisplayName))

            {

                return $"{assistant.DisplayName}";

            }

        }



        // Default: "AI Assistant - New Conversation"

        return $"{L["Chat:AIAssistant"]}";

    }



    protected virtual async Task<ChatSessionListDto?> FindExistingAssistantSessionAsync(Guid? assistantId)

    {

        var candidateSessions = MessengerState.Sessions

            .Where(session =>

                session.ConversationKind == ConversationKind.Assistant &&

                session.Status != ChatSessionStatus.Closed)

            .ToList();



        if (!assistantId.HasValue || assistantId.Value == Guid.Empty)

        {

            foreach (var candidateSession in candidateSessions)

            {

                if (!candidateSession.AssistantId.HasValue)

                {

                    return candidateSession;

                }

            }



            return null;

        }



        foreach (var candidateSession in candidateSessions)

        {

            if (assistantId.Value == candidateSession.AssistantId)

            {

                return candidateSession;

            }

        }



        return null;

    }



    protected virtual Task OpenRenameDialogAsync()

    {

        if (MessengerState.SelectedSession == null)

        {

            return Task.CompletedTask;

        }



        RenameTitleDraft = MessengerState.SelectedSession.Title

                           ?? ResolveAssistantSessionTitle(MessengerState.SelectedSession.AssistantId);

        IsRenameDialogOpen = true;

        return Task.CompletedTask;

    }



    protected virtual Task CloseRenameDialogAsync()

    {

        IsRenameDialogOpen = false;

        return Task.CompletedTask;

    }



    protected virtual void SuggestRenameTitle()

    {

        var user = MessengerState.Messages

            .Where(message => message.SenderKind is ChatMessageSenderKind.Visitor or ChatMessageSenderKind.Operator)

            .OrderBy(message => message.CreationTime)

            .Select(message => message.Body)

            .FirstOrDefault(body => !string.IsNullOrWhiteSpace(body));



        var suggested = HooshvareConversationTitleBuilder.BuildShort(user);

        if (!string.IsNullOrWhiteSpace(suggested))

        {

            RenameTitleDraft = suggested;

        }

    }



    protected virtual async Task SaveRenamedTitleAsync()

    {

        if (MessengerState.SelectedSessionId is not Guid sessionId)

        {

            return;

        }



        var title = RenameTitleDraft.Trim();

        if (string.IsNullOrWhiteSpace(title))

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var session = await SessionAppService.UpdateMySessionTitleAsync(

                sessionId,

                new UpdateChatSessionTitleInput { Title = title });

            await OnSessionUpdatedAsync(session);

            IsRenameDialogOpen = false;

        }, LoadingKeys.RenameSession);

    }



    protected virtual async Task CloseSelectedSessionAsync()

    {

        if (MessengerState.SelectedSessionId is not Guid sessionId)

        {

            return;

        }



        var confirmed = await Message.ConfirmAsync(L["CloseSession:Confirm"]);

        if (!confirmed)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            await SessionAppService.CloseMySessionAsync(sessionId);

            var session = await SessionAppService.GetAsync(sessionId);

            await OnSessionUpdatedAsync(session);

            await Message.SuccessAsync(L["CloseSession:Success"]);

        }, LoadingKeys.CloseSession);

    }



    protected virtual async Task DeleteSelectedSessionAsync()

    {

        if (MessengerState.SelectedSessionId is not Guid sessionId)

        {

            return;

        }



        await DeleteSessionAsync(sessionId);

    }



    protected virtual async Task DeleteSessionAsync(Guid sessionId)

    {

        var confirmed = await Message.ConfirmAsync(L["RemoveSession:Confirm"]);

        if (!confirmed)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            await SessionAppService.DeleteMySessionAsync(sessionId);

            MessengerState.Sessions.RemoveAll(item => item.Id == sessionId);

            if (MessengerState.SelectedSessionId == sessionId)

            {

                MessengerState.SelectedSessionId = null;

                MessengerState.SelectedSession = null;

                MessengerState.ClearMessages();

                MessengerState.ShowConversationList();

            }



            MessengerState.NotifyStateChanged();

            await Message.SuccessAsync(L["RemoveSession:Success"]);

        }, LoadingKeys.DeleteSession);

    }



    protected virtual Task StartNewAssistantConversationAsync()

    {

        var assistantId = MessengerState.SelectedSession?.AssistantId

                          ?? ResolveStartupAssistantId();

        return StartAssistantChatAsync(assistantId);

    }



    private bool _inboxReady;

    private Guid? _appliedStartupAssistantId;

    private Guid? _appliedSessionQuery;



    protected override async Task OnParametersSetAsync()

    {

        if (!_inboxReady)

        {

            return;

        }



        await EnsureStartupAssistantAsync();

        await EnsureSessionQueryAsync();

    }



    protected virtual async Task EnsureStartupAssistantAsync()

    {

        var requestedAssistantId = ResolveStartupAssistantId();

        if (requestedAssistantId == _appliedStartupAssistantId)

        {

            return;

        }



        _appliedStartupAssistantId = requestedAssistantId;

        if (!requestedAssistantId.HasValue)

        {

            return;

        }



        Logger.LogInformation("[CHAT DEBUG] Starting assistant from page parameter. AssistantId={AssistantId}", requestedAssistantId);

        var existing = await FindExistingAssistantSessionAsync(requestedAssistantId);

        if (existing != null)

        {

            await OnSessionSelectedAsync(existing.Id);

            return;

        }



        await StartAssistantChatAsync(requestedAssistantId);

    }



    protected virtual async Task EnsureSessionQueryAsync()

    {

        if (!ChatInboxSessionQuery.ShouldSelect(SessionQuery, _appliedSessionQuery, MessengerState.SelectedSessionId))

        {

            _appliedSessionQuery = SessionQuery;

            return;

        }



        var sessionId = SessionQuery!.Value;

        _appliedSessionQuery = sessionId;

        try

        {

            await SessionAppService.GetAsync(sessionId);

        }

        catch (Exception exception)

        {

            Logger.LogDebug(exception, "Ignored a session query the user cannot open. SessionId={SessionId}", sessionId);

            return;

        }



        await OnSessionSelectedAsync(sessionId);

    }



    private void WriteSessionQuery(Guid sessionId)

    {

        _appliedSessionQuery = sessionId;

        var next = NavigationManager.GetUriWithQueryParameter("session", sessionId.ToString("D"));

        if (!string.Equals(next, NavigationManager.Uri, StringComparison.Ordinal))

        {

            NavigationManager.NavigateTo(next, forceLoad: false, replace: true);

        }

    }



    protected virtual Guid? ResolveStartupAssistantId()

    {

        return ChatInboxAssistantUrl.Resolve(

            AssistantId,

            RouteAssistantId,

            Assistant,

            AgentKey,

            AssistantAvailability?.Assistants);

    }



    protected static Guid? TryParseAssistantId(string? assistantId)

    {

        return Guid.TryParse(assistantId, out var parsed) && parsed != Guid.Empty

            ? parsed

            : null;

    }



    protected virtual Task OpenNewDirectMessageDialogAsync()

    {

        IsNewDirectMessageDialogOpen = true;

        return Task.CompletedTask;

    }



    protected virtual Task CloseNewDirectMessageDialogAsync()

    {

        IsNewDirectMessageDialogOpen = false;

        return Task.CompletedTask;

    }



    protected virtual Task OpenNewGroupDialogAsync()

    {

        IsNewGroupDialogOpen = true;

        return Task.CompletedTask;

    }



    protected virtual Task CloseNewGroupDialogAsync()

    {

        IsNewGroupDialogOpen = false;

        return Task.CompletedTask;

    }



    protected virtual async Task OnDirectMessageCreatedAsync(Guid sessionId)

    {

        IsNewDirectMessageDialogOpen = false;

        await LoadSessionsAsync();

        await OnSessionSelectedAsync(sessionId);

    }



    protected virtual async Task OnGroupCreatedAsync(Guid sessionId)

    {

        IsNewGroupDialogOpen = false;

        await LoadSessionsAsync();

        await OnSessionSelectedAsync(sessionId);

    }



    private void OnMessengerStateChanged()

    {

        _ = InvokeAsync(StateHasChanged);

    }



    protected virtual async Task OnMessageReceivedAsync(ChatMessageDto message)

    {

        if (MessengerState.SelectedSessionId != message.SessionId)

        {

            return;

        }



        Logger.LogInformation("[CHAT DEBUG] Message received. SenderKind={SenderKind}, IsWaitingBefore={IsWaiting}",

            message.SenderKind, MessengerState.IsWaitingForAiResponse);



        var isEphemeralNotice = ChatMessengerState.IsEphemeralAssistantNotice(message);

        var previousUsedTokens = _hooshvareContextUsage?.UsedTokens;



        if (message.SenderKind == ChatMessageSenderKind.Assistant)

        {

            CancelAiResponseTimeout();

        }



        MessengerState.ApplyIncomingMessage(message, MessengerState.SelectedSessionId);

        if (message.SenderKind == ChatMessageSenderKind.Assistant && MessengerState.IsWaitingForAiResponse)

        {

            await StartAiResponseTimeoutAsync();

        }

        await InvokeAsync(StateHasChanged);



        if (message.SenderKind == ChatMessageSenderKind.Assistant && !isEphemeralNotice)

        {

            await RefreshHooshvareContextUsageAfterAiAsync(message.SessionId, previousUsedTokens);

            await InvokeAsync(StateHasChanged);

        }

    }



    private async Task RefreshHooshvareContextUsageAfterAiAsync(Guid sessionId, int? previousUsedTokens)

    {

        var delays = new[] { 100, 300, 700 };

        for (var attempt = 0; attempt <= delays.Length; attempt++)

        {

            if (attempt > 0)

            {

                await Task.Delay(delays[attempt - 1], ComponentCancellationToken);

            }



            await LoadHooshvareContextUsageAsync();

            Logger.LogDebug(

                "[CHAT DEBUG] Hooshvare context usage refresh after AI response completed. SessionId={SessionId} Attempt={Attempt} UsedTokens={UsedTokens}",

                sessionId,

                attempt + 1,

                _hooshvareContextUsage?.UsedTokens);



            if (_hooshvareContextUsage?.SessionId == sessionId &&

                previousUsedTokens.HasValue &&

                _hooshvareContextUsage.UsedTokens != previousUsedTokens.Value)

            {

                return;

            }



            if (_hooshvareContextUsage?.SessionId == sessionId &&

                !previousUsedTokens.HasValue &&

                _hooshvareContextUsage.UsedTokens > 0)

            {

                return;

            }

        }

    }



    protected virtual Task OnAssistantProgressAsync(ChatAssistantProgressDto progress)

    {

        if (MessengerState.SelectedSessionId != progress.SessionId)

        {

            return Task.CompletedTask;

        }



        MessengerState.ApplyAssistantProgress(progress);

        return InvokeAsync(StateHasChanged);

    }



    /// <summary>

    /// Called after the SignalR connection auto-reconnects with a new connection id. SignalR does

    /// not restore group memberships across a reconnect, so the client must re-join the active

    /// session group or it will silently stop receiving broadcasts (e.g. the assistant reply that

    /// arrives after a long AI call, during which an idle WebSocket may drop). Messages are also

    /// reloaded to recover any push missed during the disconnect window.

    /// </summary>

    protected virtual async Task OnHubReconnectedAsync(string? connectionId)

    {

        var sessionId = MessengerState.SelectedSessionId ?? ActiveHubSessionId;

        if (!sessionId.HasValue)

        {

            return;

        }



        Logger.LogInformation("[CHAT DEBUG] Hub reconnected; re-joining session group. SessionId={SessionId}, ConnectionId={ConnectionId}",

            sessionId, connectionId);



        try

        {

            await HubClientService.EnsureConnectedAsync();

            await HubClientService.JoinSessionAsync(sessionId.Value);

            await LoadMessagesAsync(sessionId.Value);

        }

        catch (Exception ex)

        {

            Logger.LogWarning(ex, "[CHAT DEBUG] Failed to restore hub session subscription after reconnect. SessionId={SessionId}", sessionId);

        }



        MessengerState.NotifyStateChanged();

        await InvokeAsync(StateHasChanged);

    }



   protected virtual async Task OnSessionUpdatedAsync(ChatSessionDto session)

    {

        var index = MessengerState.Sessions.FindIndex(item => item.Id == session.Id);

        if (index >= 0)

        {

            MessengerState.Sessions[index] = new ChatSessionListDto

            {

                Id = session.Id,

                TenantId = session.TenantId,

                Title = session.Title,

                AccessMode = session.AccessMode,

                ConversationKind = session.ConversationKind,

                ChannelOrigin = session.ChannelOrigin,

                Status = session.Status,

                AssistantWorkspaceId = session.AssistantWorkspaceId,

                AssistantWorkspaceName = session.AssistantWorkspaceName,

                AssistantId = session.AssistantId,

                IsExternallyOrchestrated = session.IsExternallyOrchestrated,

                Origin = session.Origin,

                LastMessageTime = session.LastMessageTime,

                ParticipantCount = session.Participants.Count,

                CreationTime = session.CreationTime

            };

        }



        if (MessengerState.SelectedSessionId == session.Id)

        {

            MessengerState.SelectedSession = session;

        }



        MessengerState.NotifyStateChanged();

        await InvokeAsync(StateHasChanged);

    }



    protected virtual Task OnUsageLimitExceededAsync(ChatUsageCheckResultDto result)

    {

        MessengerState.ApplyUsageLimit(result);

        return InvokeAsync(StateHasChanged);

    }



    protected string? GetSignInUrl()

    {

        return NavigationManager.ToAbsoluteUri("/account/login").ToString();

    }



    public async ValueTask DisposeAsync()

    {

        CancelAiResponseTimeout();

        MessengerState.StateChanged -= OnMessengerStateChanged;



       HubClientService.MessageReceived -= OnMessageReceivedAsync;

       HubClientService.SessionUpdated -= OnSessionUpdatedAsync;

       HubClientService.UsageLimitExceeded -= OnUsageLimitExceededAsync;

        HubClientService.AssistantProgress -= OnAssistantProgressAsync;

        HubClientService.Reconnected -= OnHubReconnectedAsync;



        if (ActiveHubSessionId.HasValue)

        {

            await HubClientService.LeaveSessionAsync(ActiveHubSessionId.Value);

        }



        _sessionSelectionLock.Dispose();

    }

}

