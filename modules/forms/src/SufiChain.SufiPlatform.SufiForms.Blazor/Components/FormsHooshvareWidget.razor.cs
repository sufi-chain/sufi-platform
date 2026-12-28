using System.Globalization;

using Microsoft.AspNetCore.Components;

using Microsoft.Extensions.Localization;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.UI.Layout;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiForms.Hooshvare;



namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;



/// <summary>

/// Forms record hooshvare popup. Uses the shared <c>HooshvareChatWidget</c> surface

/// (same popup as Calendar) with Analyst vs Assistant mode

/// and confirmation-gated mutations for the Assistant.

/// </summary>

public partial class FormsHooshvareWidget : SufiFormsComponentBase

{

    private IDisposable? _globalLauncher;



    protected override void OnInitialized()

    {

        _globalLauncher = AiLauncherSuppression.Begin(ScopedServices);

    }



    protected override void Dispose(bool disposing)

    {

        if (disposing)

        {

            _globalLauncher?.Dispose();

        }



        base.Dispose(disposing);

    }

    private static readonly IReadOnlyList<string> DefaultAnalystShortcuts =

    [

        "List forms",

        "Describe this form's schema",

        "Query records in this form"

    ];



    private static readonly IReadOnlyList<string> DefaultAssistantShortcuts =

    [

        "Create a new record",

        "Update an existing record"

    ];



    [Parameter] public bool Open { get; set; }

    [Parameter] public EventCallback<bool> OpenChanged { get; set; }



    /// <summary>The active form key. Sent as required context on every request.</summary>

    [Parameter] public string FormKey { get; set; } = string.Empty;

    [Parameter] public string? FormDisplayName { get; set; }



    protected string EffectiveFormDisplayName =>

        string.IsNullOrWhiteSpace(FormDisplayName) ? FormKey : FormDisplayName;



    /// <summary>Optional record id to pre-populate context for the Assistant (e.g. when editing).</summary>

    [Parameter] public string? RecordId { get; set; }



    /// <summary>Optional serialized current field values for the Assistant context.</summary>

    [Parameter] public string? CurrentValues { get; set; }



    /// <summary>Optional schema version for the Assistant context.</summary>

    [Parameter] public string? SchemaVersion { get; set; }



    /// <summary>Analyst (read-only) or Assistant (mutation with confirmation).</summary>

    [Parameter] public FormsHooshvareMode Mode { get; set; } = FormsHooshvareMode.Analyst;



    [Parameter] public EventCallback<FormsHooshvareMode> ModeChanged { get; set; }



    /// <summary>Raised after a successful Assistant turn that may have mutated records.</summary>

    [Parameter] public EventCallback OnRecordsMayHaveChanged { get; set; }



    [Inject] protected IFormRecordHooshvareAppService RecordHooshvare { get; set; } = default!;

    [Inject] protected IChatComposerCapabilitiesAppService ComposerCapabilities { get; set; } = default!;

    private IHooshvareCatalogAppService? _hooshvareCatalogAppService;
    protected IHooshvareCatalogAppService? HooshvareCatalogAppService
    {
        get => LazyGetService(ref _hooshvareCatalogAppService);
        set => _hooshvareCatalogAppService = value;
    }

    [Inject] new IStringLocalizerFactory StringLocalizerFactory { get; set; } = default!;



    protected ChatMessengerState MessengerState { get; } = new();



    protected bool IsAvailable { get; set; }

    protected string? UnavailableMessage { get; set; }

    protected string? ConfiguredWorkspaceName { get; set; }

    protected IReadOnlyList<string> ShortcutPrompts { get; set; } = DefaultAnalystShortcuts;

    protected bool IsConfirmed { get; set; }

    protected string? SessionContextSummary { get; set; }



    protected bool HasActiveConversation =>

        MessengerState.Messages.Count > 0 || !string.IsNullOrWhiteSpace(MessengerState.DraftMessage);



    protected string? HooshvareDisplayName { get; set; }



    protected string ConversationTitle =>

        !string.IsNullOrWhiteSpace(HooshvareDisplayName)

            ? HooshvareDisplayName

            : Mode == FormsHooshvareMode.Analyst

            ? L["Forms.Hooshvare.AnalystTitle"]

            : L["Forms.Hooshvare.AssistantTitle"];



    private Guid? _resolvedHooshvareId;

    private Guid _resolvedWorkspaceId;

    private bool _allowUserModelSelection;

    private bool _allowComposerEmoji = true;

    private bool _allowComposerAudio;

    private bool _allowComposerAttachment;

    private bool _allowComposerContext;

    private Guid? _modelConfigurationId;

    private string? _boundFormKey;

    private FormsHooshvareMode? _boundMode;

    private bool _availabilityLoaded;

    private int _conversationVersion;

    private bool _isLoadingHooshvare;

    protected bool IsBusy => MessengerState.IsSendingMessage || _isLoadingHooshvare;

    private bool _configuredPersistChatSession;

    private bool? _persistChatSessionOverride;

    protected bool PersistChatSession => _persistChatSessionOverride ?? _configuredPersistChatSession;

    protected string HooshvareKey => Mode == FormsHooshvareMode.Analyst

        ? SufiFormsHooshvareKeys.RecordAnalyst

        : SufiFormsHooshvareKeys.RecordAssistant;



    protected override async Task OnParametersSetAsync()

    {

        await base.OnParametersSetAsync();



        var formChanged = !string.Equals(_boundFormKey, FormKey, StringComparison.Ordinal);

        var modeChanged = _boundMode != Mode;



        if (formChanged || modeChanged)

        {

            _boundFormKey = FormKey;

            _boundMode = Mode;

            _availabilityLoaded = false;

            ClearConversation(keepDraft: false);

        }



        if (!_availabilityLoaded)

        {

            await EnsureAvailabilityAsync();

        }



        UpdateSessionContextSummary();

    }



    protected virtual async Task OnOpenChangedAsync(bool open)

    {

        Open = open;

        if (open && !IsBusy)

        {

            await EnsureAvailabilityAsync();

        }



        await OpenChanged.InvokeAsync(open);

    }



    protected virtual async Task SetModeAsync(FormsHooshvareMode mode)

    {

        if (Mode == mode || IsBusy)

        {

            return;

        }



        Mode = mode;

        _boundMode = mode;

        IsConfirmed = false;

        _availabilityLoaded = false;

        ClearConversation(keepDraft: false);

        await ModeChanged.InvokeAsync(mode);

        if (Open)

        {

            await EnsureAvailabilityAsync();

        }



        await InvokeAsync(StateHasChanged);

    }



    protected virtual Task OnConfirmedChangedAsync(bool value)

    {

        IsConfirmed = value;

        UpdateSessionContextSummary();

        return InvokeAsync(StateHasChanged);

    }



    protected Task OnPersistChatSessionChangedAsync(bool value)

    {

        _persistChatSessionOverride = value;

        return Task.CompletedTask;

    }



    protected virtual async Task OnShortcutSelectedAsync(string shortcut)

    {

        MessengerState.DraftMessage = shortcut;

        MessengerState.NotifyStateChanged();

        await InvokeAsync(StateHasChanged);

    }



    protected virtual async Task OnSendMessageAsync(ChatComposerSendRequest request)

    {

        if (!IsAvailable || IsBusy ||

            (string.IsNullOrWhiteSpace(request.Body) && request.AttachmentFileIds.Count == 0))

        {

            return;

        }



        if (!_resolvedHooshvareId.HasValue)

        {

            await EnsureAvailabilityAsync();

            if (!_resolvedHooshvareId.HasValue)

            {

                return;

            }

        }



        if (!MessengerState.SelectedSessionId.HasValue)

        {

            await CreateComposerSessionAsync();

        }



        var prompt = string.IsNullOrWhiteSpace(request.Body) ? L["Forms.Hooshvare.AttachmentRequest"].Value : request.Body.Trim();

        var attachments = request.AttachmentFileIds.ToList();

        var history = BuildConversationHistory();

        var turnFormKey = FormKey;

        var turnMode = Mode;

        var turnConfirmed = IsConfirmed;

        var turnSessionId = MessengerState.SelectedSessionId;

        var turnVersion = _conversationVersion;

        var input = new FormRecordHooshvareInput

        {

            HooshvareKey = HooshvareKey,

            FormKey = turnFormKey,

            RecordId = RecordId,

            CurrentValues = CurrentValues,

            SchemaVersion = SchemaVersion,

            Confirmed = turnConfirmed,

            SessionId = turnSessionId,

            Message = prompt,

            AttachmentFileIds = attachments,

            History = history,

            PersistChatSession = PersistChatSession,

            ModelConfigurationId = request.ModelConfigurationId ?? _modelConfigurationId,
            ReasoningEffort = request.ReasoningEffort

        };



        var userMessage = AddLocalMessage(prompt, ChatMessageSenderKind.Operator);

        userMessage.AttachmentFileIds = attachments;

        MessengerState.ClearDraft();

        MessengerState.IsSendingMessage = true;

        MessengerState.ClearAiProgress();

        MessengerState.IsWaitingForAiResponse = true;

        MessengerState.NotifyStateChanged();

        await InvokeAsync(StateHasChanged);



        try

        {

            var result = await RecordHooshvare.SendAsync(input);



            if (_conversationVersion != turnVersion) return;

            MessengerState.SelectedSessionId = result.SessionId ?? turnSessionId;



            if (!string.IsNullOrWhiteSpace(result.WorkspaceName))

            {

                ConfiguredWorkspaceName = result.WorkspaceName;

            }



            AddLocalMessage(

                string.IsNullOrWhiteSpace(result.Message) ? L["Forms.Hooshvare.EmptyReply"] : result.Message,

                ChatMessageSenderKind.Assistant);



            MessengerState.IsWaitingForAiResponse = false;



            if (turnMode == FormsHooshvareMode.Assistant && turnConfirmed)

            {

                await OnRecordsMayHaveChanged.InvokeAsync();

            }

        }

        catch (Exception ex)

        {

            Logger.LogError(

                ex,

                "SufiForms hooshvare request failed. Mode={Mode}, FormKey={FormKey}, PromptLength={PromptLength}",

                Mode,

                FormKey,

                prompt.Length);

            if (_conversationVersion == turnVersion)

            {

                MessengerState.Messages.Remove(userMessage);

                MessengerState.DraftMessage = request.Body;

                MessengerState.DraftAttachmentFileIds = attachments;

                MessengerState.DraftMetadata = request.Metadata;

                MessengerState.FailAiResponse(L["Forms.Hooshvare.Failed"]);

            }

        }

        finally

        {

            if (_conversationVersion == turnVersion)

            {

                MessengerState.IsSendingMessage = false;

                UpdateSessionContextSummary();

                MessengerState.NotifyStateChanged();

                await InvokeAsync(StateHasChanged);

            }

        }

    }



    protected virtual async Task EnsureAvailabilityAsync()

    {

        _availabilityLoaded = true;

        HooshvareDisplayName = null;

        var catalog = HooshvareCatalogAppService;
        if (catalog == null)
        {
            SetUnavailable(L["Forms.Hooshvare.Unavailable"]);
            return;
        }



        if (string.IsNullOrWhiteSpace(FormKey))

        {

            SetUnavailable(L["Forms.Hooshvare.SelectFormFirst"]);

            return;

        }



        var hooshvareKey = Mode == FormsHooshvareMode.Analyst

            ? SufiFormsHooshvareKeys.RecordAnalyst

            : SufiFormsHooshvareKeys.RecordAssistant;

        var version = _conversationVersion;

        _isLoadingHooshvare = true;

        IsAvailable = false;

        UnavailableMessage = L["Loading"];



        try

        {

            var hooshvare = await catalog.GetByKeyAsync(hooshvareKey);

            if (version != _conversationVersion) return;

            HooshvareDisplayName = hooshvare.DisplayName;

            _resolvedHooshvareId = hooshvare.Id;

            _resolvedWorkspaceId = hooshvare.WorkspaceId;

            _allowUserModelSelection = hooshvare.AllowUserModelSelection;

            _allowComposerEmoji = hooshvare.AllowComposerEmoji;

            _allowComposerAudio = hooshvare.AllowComposerAudio;

            _allowComposerAttachment = hooshvare.AllowComposerAttachment;

            _allowComposerContext = hooshvare.AllowComposerContext;

            _configuredPersistChatSession = hooshvare.PersistChatSession;

            ConfiguredWorkspaceName = string.IsNullOrWhiteSpace(hooshvare.WorkspaceName)

                ? null

                : hooshvare.WorkspaceName;

            var resolvedShortcuts = HooshvareShortcutPromptsDocument

                .Resolve(hooshvare.ShortcutPromptsJson, CultureInfo.CurrentUICulture.Name, StringLocalizerFactory)

                .Where(item => !string.IsNullOrWhiteSpace(item))

                .ToList();



            ShortcutPrompts = resolvedShortcuts.Count > 0

                ? resolvedShortcuts

                : Mode == FormsHooshvareMode.Analyst

                    ? DefaultAnalystShortcuts

                    : DefaultAssistantShortcuts;



            if (Open)

            {

                await EnsureComposerAsync();

            }

            if (version != _conversationVersion) return;

            IsAvailable = true;

            UnavailableMessage = null;

        }

        catch (Exception ex)

        {

            Logger.LogWarning(

                ex,

                "SufiForms hooshvare unavailable. Mode={Mode}, Key={HooshvareKey}",

                Mode,

                hooshvareKey);



            if (version == _conversationVersion) SetUnavailable(L["Forms.Hooshvare.Unavailable"]);

        }

        finally

        {

            if (version == _conversationVersion) _isLoadingHooshvare = false;

        }

    }



    protected virtual async Task CreateComposerSessionAsync()

    {

        var version = _conversationVersion;

        var sessionId = await RecordHooshvare.CreateSessionAsync(new FormRecordHooshvareSessionInput

        {

            HooshvareKey = HooshvareKey,

            FormKey = FormKey

        });

        if (version != _conversationVersion) return;

        MessengerState.SelectedSessionId = sessionId;

    }



    protected virtual async Task EnsureComposerAsync()

    {

        var version = _conversationVersion;

        try

        {

            var capabilities = await ComposerCapabilities.GetAsync(MessengerState.SelectedSessionId);

            if (version != _conversationVersion) return;

            capabilities.CanRecordVoice &= _allowComposerAudio;

            capabilities.CanAttachFiles &= _allowComposerAttachment;

            capabilities.CanShareLocation = capabilities.CanPickFromGallery = false;

            capabilities.AllowedFileTypes &= ChatAttachmentAllowedFileTypes.Image | ChatAttachmentAllowedFileTypes.Audio;

            capabilities.CanAttachFiles &= capabilities.AllowedFileTypes != ChatAttachmentAllowedFileTypes.None;

            MessengerState.ComposerCapabilities = capabilities;

        }

        catch (Exception exception)

        {

            if (version != _conversationVersion) return;

            MessengerState.ComposerCapabilities = null;

            Logger.LogWarning(exception, "Could not initialize the forms record hooshvare composer.");

            await Message.WarnAsync(L["Forms.Hooshvare.ComposerUnavailable"]);

        }

    }

    protected virtual List<FormRecordHooshvareMessageDto> BuildConversationHistory()

    {

        return MessengerState.Messages

            .Where(message => !ChatMessengerState.IsEphemeralAssistantNotice(message))

            .Where(message => !string.IsNullOrWhiteSpace(message.Body))

            .Select(message => new FormRecordHooshvareMessageDto

            {

                IsAssistant = message.SenderKind == ChatMessageSenderKind.Assistant,

                Content = message.Body,

                AttachmentFileIds = message.AttachmentFileIds.ToList()

            })

            .ToList();

    }



    protected virtual ChatMessageDto AddLocalMessage(string body, ChatMessageSenderKind senderKind)

    {

        var message = new ChatMessageDto

        {

            Id = Guid.NewGuid(),

            SessionId = MessengerState.SelectedSessionId ?? Guid.Empty,

            Body = body,

            SenderKind = senderKind,

            SenderUserId = senderKind == ChatMessageSenderKind.Operator ? CurrentUser.Id : null,

            CreationTime = DateTime.UtcNow

        };

        MessengerState.Messages.Add(message);

        return message;

    }



    protected virtual void ClearConversation(bool keepDraft)

    {

        _conversationVersion++;

        _isLoadingHooshvare = false;

        MessengerState.SelectedSessionId = null;

        MessengerState.SelectedSession = null;

        MessengerState.ComposerCapabilities = null;

        _persistChatSessionOverride = null;

        _configuredPersistChatSession = false;

        _modelConfigurationId = null;

        IsConfirmed = false;

        MessengerState.Messages.Clear();

        if (!keepDraft)

        {

            MessengerState.ClearDraft();

        }



        MessengerState.ClearAiProgress();

        MessengerState.IsWaitingForAiResponse = false;

        MessengerState.IsSendingMessage = false;

        MessengerState.NotifyStateChanged();

        UpdateSessionContextSummary();

    }



    protected virtual void SetUnavailable(string message)

    {

        IsAvailable = false;

        UnavailableMessage = message;

        _resolvedHooshvareId = null;

        _resolvedWorkspaceId = Guid.Empty;

        _allowUserModelSelection = false;

        _allowComposerEmoji = true;

        _allowComposerAudio = false;

        _allowComposerAttachment = false;

        _allowComposerContext = false;

        _modelConfigurationId = null;

        ConfiguredWorkspaceName = null;

        ShortcutPrompts = Array.Empty<string>();

    }



    protected virtual void UpdateSessionContextSummary()

    {

        if (string.IsNullOrWhiteSpace(FormKey))

        {

            SessionContextSummary = null;

            return;

        }



        var modeLabel = Mode == FormsHooshvareMode.Analyst

            ? L["Forms.Hooshvare.AnalystTab"]

            : L["Forms.Hooshvare.AssistantTab"];



        SessionContextSummary = Mode == FormsHooshvareMode.Assistant

            ? $"{modeLabel} · {FormKey} · {(IsConfirmed ? L["Forms.Hooshvare.ModeConfirmed"] : L["Forms.Hooshvare.ModePreview"])}"

            : $"{modeLabel} · {FormKey}";

    }



    private Task OnModelConfigurationIdChangedAsync(Guid? modelConfigurationId)

    {

        _modelConfigurationId = modelConfigurationId;

        return Task.CompletedTask;

    }

}

