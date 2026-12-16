using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiBlazor.Components.Conversation;
using SufiChain.SufiBlazor.Components.Maps;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatComposer : ChatPublicComponentBase, IAsyncDisposable
{
    protected IChatComposerUploadAppService UploadAppService => LazyGetRequiredService(ref _uploadAppService);
    private IChatComposerUploadAppService? _uploadAppService;

    // IMPORTANT: Inject via Blazor [Inject] (renderer/circuit scope) — NOT LazyGetRequiredService.
    // SufiComponentBase is an OwningComponentBase; its ScopedServices is a child scope whose
    // IJSRuntime is NOT attached to the live SignalR circuit, so JS interop would throw
    // "JavaScript interop calls cannot be issued ... statically rendered". Blazor [Inject] resolves
    // ChatComposerJsInterop from the circuit scope, giving the live RemoteJSRuntime.
    [Inject]
    protected ChatComposerJsInterop ComposerJs { get; set; } = default!;

    [Parameter]
    public Guid? SessionId { get; set; }

    /// <summary>
    /// Anonymous LiveChat visitor token passed through to trusted in-process uploads.
    /// </summary>
    [Parameter]
    public string? AnonymousVisitorId { get; set; }

    [Parameter]
    public ChatComposerProfile Profile { get; set; } = ChatComposerProfile.Messenger;

    [Parameter]
    public ChatComposerCapabilitiesDto? Capabilities { get; set; }

    [Parameter]
    public string? Placeholder { get; set; }

    [Parameter]
    public string? SendLabel { get; set; }

    [Parameter]
    public RenderFragment? FooterContent { get; set; }

    [Parameter]
    public string DraftMessage { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> DraftMessageChanged { get; set; }

    /// <summary>
    /// Fires on each keystroke. Unlike <see cref="DraftMessageChanged"/>, parents must not
    /// write this value back into <see cref="DraftMessage"/>; that round-trip remounts the textarea.
    /// </summary>
    [Parameter]
    public EventCallback<string> TypingChanged { get; set; }

    [Parameter]
    public List<Guid> DraftAttachmentFileIds { get; set; } = new();

    [Parameter]
    public EventCallback<List<Guid>> DraftAttachmentFileIdsChanged { get; set; }

    [Parameter]
    public ChatMessageMetadataModel? DraftMetadata { get; set; }

    [Parameter]
    public EventCallback<ChatMessageMetadataModel?> DraftMetadataChanged { get; set; }

    [Parameter]
    public EventCallback<ChatComposerSendRequest> OnSend { get; set; }

    [Parameter]
    public bool IsDisabled { get; set; }

    [Parameter]
    public bool IsSending { get; set; }

    /// <summary>
    /// sufi-chain#551: cancels the in-flight assistant turn.
    /// LiveChat shows it while <see cref="IsSending"/> is true.
    /// A Hooshvare or assistant composer also shows it for the whole held turn
    /// (the same span as the spinner), and it stays enabled when the send button and the text box are disabled.
    /// </summary>
    [Parameter]
    public EventCallback OnStop { get; set; }

    [Parameter]
    public string? StopLabel { get; set; }

    [Parameter]
    public bool IsSignupRequired { get; set; }

    [Parameter]
    public string? SignupRequiredLocalizationKey { get; set; }

    [Parameter]
    public string? SignInUrl { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public RenderFragment? ComposerToolbar { get; set; }

    /// <summary>
    /// Send-adjacent cluster (shortcut popover). Stays on the trailing side
    /// next to send even when leading tools appear from hooshvare config.
    /// </summary>
    [Parameter]
    public RenderFragment? TrailingActions { get; set; }

    /// <summary>
    /// When true, shows a lock toggle in StartActions (ticketing-style internal note).
    /// </summary>
    [Parameter]
    public bool ShowInternalNoteToggle { get; set; }

    [Parameter]
    public bool IsInternalNote { get; set; }

    [Parameter]
    public EventCallback<bool> IsInternalNoteChanged { get; set; }

    [Parameter]
    public bool RequireSessionForRichActions { get; set; } = true;

    /// <summary>Hides the emoji picker even when the profile would show it.</summary>
    [Parameter]
    public bool HideEmoji { get; set; }

    /// <summary>Hides voice recording even when the profile and capabilities would show it.</summary>
    [Parameter]
    public bool HideVoice { get; set; }

    /// <summary>Shown on a visible but disabled microphone when voice cannot start.</summary>
    [Parameter]
    public string? VoiceUnavailableHint { get; set; }

    /// <summary>Hides file attachments even when the profile and capabilities would show them.</summary>
    [Parameter]
    public bool HideAttachments { get; set; }

    /// <summary>When false, image attachments are hidden for the selected chat route. Null keeps the profile.</summary>
    [Parameter]
    public bool? ModelAcceptsImageInput { get; set; }

    /// <summary>When set, only PDF is offered, and only when the value is true.</summary>
    [Parameter]
    public bool? ModelAcceptsFileInput { get; set; }

    /// <summary>
    /// Assistant conversations transcribe approved voice locally and send text only.
    /// Direct/group conversations upload the recording only after Send.
    /// </summary>
    [Parameter]
    public bool IsAssistantConversation { get; set; }

    private SbConversationComposer? _conversationComposer;
    private ElementReference _shellRef;
    private ElementReference _photoInputRef;
    private ElementReference _documentInputRef;
    private readonly string _photoInputId = $"chat-composer-photo-{Guid.NewGuid():N}";
    private readonly string _documentInputId = $"chat-composer-document-{Guid.NewGuid():N}";
   private string _draft = string.Empty;
   /// <summary>
   /// Last <see cref="DraftMessage"/> value adopted from the parent.
   /// Used so hub/timer parent re-renders do not wipe in-progress local typing
   /// when we intentionally skip per-keystroke <see cref="DraftMessageChanged"/> notifies.
   /// </summary>
   private string _lastParentDraft = string.Empty;
   private bool _isBusy;
   private bool _holdDraftForResponse;
   private bool _stoppedThisSend;
   private bool _notifyDraftCleared;
   private int _sendDepth;
   private bool _flushingFollowUp;
   private readonly Queue<ChatComposerSendRequest> _followUps = new();
   private Guid? _heldSessionId;
    private bool _isRecordingVoice;

    private string? _voiceError;
#pragma warning disable CS0414 // Set when the interactive circuit attaches; used by a later composer gate.
    private bool _isInteractiveRendered;
#pragma warning restore CS0414
    private bool _locationPickerOpen;
    private SbGeoPosition? _locationDraft;
    private readonly List<ChatComposerPendingItem> _pendingItems = new();

    protected bool ShowRichActions =>
        Capabilities?.CanUseRichComposer == true &&
        (!RequireSessionForRichActions || SessionId.HasValue);

    protected bool AllowsEmoji =>
        Profile is ChatComposerProfile.Messenger
            or ChatComposerProfile.LiveChatVisitor
            or ChatComposerProfile.LiveChatOperator
            or ChatComposerProfile.Hooshvare;

    protected bool AllowsAttach =>
        Profile is not ChatComposerProfile.Comment || Capabilities?.CanAttachFiles == true;

    protected bool AllowsVoice =>
        Profile is ChatComposerProfile.Messenger
            or ChatComposerProfile.LiveChatVisitor
            or ChatComposerProfile.LiveChatOperator
            or ChatComposerProfile.Hooshvare;

    protected bool AllowsLocation =>
        Profile is ChatComposerProfile.Messenger
            or ChatComposerProfile.LiveChatVisitor
            or ChatComposerProfile.LiveChatOperator
            or ChatComposerProfile.Ticketing;

    protected bool ShowEmojiSlot => AllowsEmoji && ShowRichActions && !HideEmoji;

    protected bool ShowVoiceSlot =>
        AllowsVoice &&
        ShowRichActions &&
        ComposerVoiceVisibility.ShowSlot(
            HideVoice,
            Capabilities?.CanRecordVoice == true,
            !string.IsNullOrWhiteSpace(VoiceUnavailableHint));

    protected bool VoiceButtonDisabled =>
        IsDisabled || ComposerIsSending || Capabilities?.CanRecordVoice != true;

    protected string VoiceButtonTitle =>
        !string.IsNullOrWhiteSpace(VoiceUnavailableHint)
            ? L[VoiceUnavailableHint]
            : L["Composer:VoiceMessage"];

    protected bool ShowAttachmentMenuSlot =>
        ShowRichActions &&
        !HideAttachments &&
        ((AllowsAttach && Capabilities?.CanAttachFiles == true &&
          (!string.IsNullOrEmpty(PhotoAccept) || !string.IsNullOrEmpty(DocumentAccept))) ||
         (AllowsLocation && Capabilities?.CanShareLocation == true));

    protected string PhotoAccept => string.Join(",", new[]
    {
        ModelAcceptsImageInput != false &&
        Capabilities?.AllowedFileTypes.HasFlag(ChatAttachmentAllowedFileTypes.Image) == true ? "image/*" : null,
        ModelAcceptsImageInput == null &&
        Capabilities?.AllowedFileTypes.HasFlag(ChatAttachmentAllowedFileTypes.Video) == true ? "video/*" : null
    }.Where(value => value != null));

    protected string DocumentAccept
    {
        get
        {
            if (ModelAcceptsFileInput.HasValue)
            {
                return ModelAcceptsFileInput.Value ? ".pdf,application/pdf" : string.Empty;
            }

            return string.Join(",", new[]
            {
                Capabilities?.AllowedFileTypes.HasFlag(ChatAttachmentAllowedFileTypes.Document) == true ? ".pdf,.doc,.docx,.txt,.md,application/pdf" : null,
                Capabilities?.AllowedFileTypes.HasFlag(ChatAttachmentAllowedFileTypes.Audio) == true ? "audio/*" : null
            }.Where(value => value != null));
        }
    }

    protected bool ShowInternalNoteSlot =>
        ShowInternalNoteToggle ||
        Profile is ChatComposerProfile.LiveChatOperator or ChatComposerProfile.Ticketing;

    protected string ResolvedPlaceholder =>
        !string.IsNullOrWhiteSpace(Placeholder)
            ? Placeholder!
            : (IsInternalNote ? L["Composer:InternalNotePlaceholder"] : L["Messenger:TypeMessage"]);

    protected string ResolvedSendLabel =>
        !string.IsNullOrWhiteSpace(SendLabel)
            ? SendLabel!
            : (IsInternalNote ? L["Composer:InternalNote"] : L["Messenger:Send"]);

    protected bool CanStop =>
        OnStop.HasDelegate &&
        (IsSending || (HoldDraftUntilResponse && (_isBusy || _holdDraftForResponse)));

    protected string ResolvedStopLabel =>
        !string.IsNullOrWhiteSpace(StopLabel) ? StopLabel! : L["Composer:Stop"];

    protected async Task StopAsync()
    {
        _stoppedThisSend = true;
        await OnStop.InvokeAsync();
    }

    protected bool HasPendingContent => _pendingItems.Count > 0;

    protected bool CanSend =>
        !string.IsNullOrWhiteSpace(_draft) || _pendingItems.Any(item => item.Kind != ChatComposerPendingKind.Text);

    /// <summary>
    /// Assistant and Hooshvare turns keep the request text until the reply finishes.
    /// </summary>
    protected bool HoldDraftUntilResponse =>
        IsAssistantConversation || Profile == ChatComposerProfile.Hooshvare;

    /// <summary>
    /// True only while this composer is handing the current text to the host.
    /// An assistant or Hooshvare turn that is still running must not count:
    /// <see cref="IsSending"/> stays true until the reply, and treating that as
    /// busy made a second message return before it was persisted.
    /// </summary>
    protected bool ComposerIsSending =>
        _isBusy || _holdDraftForResponse || (IsSending && !HoldDraftUntilResponse);

    protected bool HasQueuedFollowUp => _followUps.Count > 0;

    protected override void OnParametersSet()
    {
        if (_holdDraftForResponse && SessionId != _heldSessionId)
        {
            _holdDraftForResponse = false;
        }

        if (_holdDraftForResponse && !IsSending && !_isBusy)
        {
            ClearHeldDraft();
        }
        else if (!_holdDraftForResponse)
        {
            // Adopt parent draft only when the parent value actually changed (send clear,
            // session remount, programmatic set). Do NOT overwrite local typing on every
            // unrelated parent StateHasChanged — draft is kept local during keystrokes.
            var parentDraft = DraftMessage ?? string.Empty;
            if (!string.Equals(parentDraft, _lastParentDraft, StringComparison.Ordinal))
            {
                var previousParent = _lastParentDraft;
                // The parent clear belongs to the message we just accepted.
                // A newer local draft (the follow-up the user is typing) stays.
                var keepLocalFollowUp = !string.IsNullOrEmpty(_draft)
                    && !string.Equals(_draft, previousParent, StringComparison.Ordinal)
                    && string.IsNullOrEmpty(parentDraft);
                _lastParentDraft = parentDraft;
                if (!keepLocalFollowUp)
                {
                    _draft = parentDraft;
                }
            }
        }

        SyncPendingItemsFromParameters();
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        await NotifyDraftClearedAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            _isInteractiveRendered = true;
        }
    }

    protected string GetSignupRequiredMessage()
    {
        var key = string.IsNullOrWhiteSpace(SignupRequiredLocalizationKey)
            ? "Chat:AuthenticationRequired"
            : SignupRequiredLocalizationKey;

        return L[key];
    }

    private bool _skipEmptyTyping;

    protected void NoteOutgoingSend() => _skipEmptyTyping = true;

   protected async Task OnShellDraftChangedAsync(string value)
   {
       var next = value ?? string.Empty;
       if (string.IsNullOrWhiteSpace(next) && _skipEmptyTyping)
       {
           _skipEmptyTyping = false;
           _draft = next;
           return;
       }

       _skipEmptyTyping = false;
       _draft = next;
       // Do not raise DraftMessageChanged on every keystroke. Parent EventCallback
       // re-renders the host page (e.g. OperatorConsole) and remounts this composer,
       // which replaces the textarea DOM node and drops focus to <body>.
       // Draft text is delivered via OnSend; parent DraftMessage is for external reset only.
       if (TypingChanged.HasDelegate)
       {
           await TypingChanged.InvokeAsync(next);
       }
   }

   protected async Task OnShellSendAsync(SbConversationSendRequest request)
   {
       // The shell snapshots the body before this callback. Human chats have already
       // cleared their textarea; assistant chats still show the same text.
       // The empty value that follows a send is not a typing signal.
       NoteOutgoingSend();
       if (!string.IsNullOrEmpty(request.Body))
       {
           _draft = request.Body;
       }

       await SendAsync();
       // A voice transcript is a draft for review, not a completed message send.
       // Assistant turns also return the held request so the shell keeps it visible.
       request.DraftAfterSend = _draft;
   }

   protected async Task ToggleInternalNoteAsync()
   {
       await IsInternalNoteChanged.InvokeAsync(!IsInternalNote);
   }

   protected Task InsertEmojiAsync(string emoji)
   {
       // Simple append - no cursor position management needed
       _draft += emoji;
       return Task.CompletedTask;
   }

    protected Task ShareLocationAsync()
    {
        Logger.LogDebug("[ChatComposer] ShareLocationAsync invoked (SessionId={SessionId}, CanShareLocation={CanShare})",
            SessionId, Capabilities?.CanShareLocation);

        if (SessionId == null || !AllowsLocation || Capabilities?.CanShareLocation != true)
        {
            Logger.LogDebug("[ChatComposer] ShareLocationAsync skipped — no session or capability disabled");
            return Task.CompletedTask;
        }

        if (DraftMetadata?.ContentKind == ChatMessageContentKind.Location && DraftMetadata.Location != null)
        {
            _locationDraft = new SbGeoPosition
            {
                Latitude = DraftMetadata.Location.Latitude,
                Longitude = DraftMetadata.Location.Longitude,
                AccuracyMeters = DraftMetadata.Location.AccuracyMeters,
                Label = DraftMetadata.Location.Label
            };
        }
        else
        {
            _locationDraft = null;
        }

        _locationPickerOpen = true;
        return Task.CompletedTask;
    }

    protected Task OnLocationDraftChangedAsync(SbGeoPosition? position)
    {
        _locationDraft = position;
        return Task.CompletedTask;
    }

    protected async Task HandleLocationConfirmedAsync(SbGeoPosition position)
    {
        var label = string.IsNullOrWhiteSpace(position.Label)
            ? L["Composer:LocationShared"].Value
            : position.Label;

        var metadata = ChatMessageMetadata.CreateLocation(
            position.Latitude,
            position.Longitude,
            position.AccuracyMeters,
            label);

        DraftMetadata = metadata;
        await DraftMetadataChanged.InvokeAsync(metadata);

        _pendingItems.RemoveAll(item => item.Kind == ChatComposerPendingKind.Location);
        _pendingItems.Add(new ChatComposerPendingItem
        {
            Kind = ChatComposerPendingKind.Location,
            Label = label
        });

        _locationDraft = position;
        _locationPickerOpen = false;
    }

    protected async Task OnPhotoInputChangedAsync(ChangeEventArgs args)
    {
        Logger.LogDebug("[ChatComposer] OnPhotoInputChangedAsync fired (file input changed)");
        await UploadFromInputAsync(_photoInputRef, "photo");
    }

    protected async Task OnDocumentInputChangedAsync(ChangeEventArgs args)
    {
        Logger.LogDebug("[ChatComposer] OnDocumentInputChangedAsync fired (file input changed)");
        await UploadFromInputAsync(_documentInputRef, "document");
    }

    protected async Task StartVoiceRecordingAsync()
    {
        Logger.LogDebug("[ChatComposer] StartVoiceRecordingAsync invoked (CanRecordVoice={CanRecord})", Capabilities?.CanRecordVoice);

        if (Capabilities?.CanRecordVoice != true)
        {
            _voiceError = L["Composer:VoiceDisabled"];
            Logger.LogDebug("[ChatComposer] StartVoiceRecordingAsync skipped — voice capability disabled");
            return;
        }

        try
        {
            _voiceError = null;
            _isRecordingVoice = true;
            await DiscardLocalVoicePreviewAsync();
            await ComposerJs.StartVoiceRecordingAsync();
            Logger.LogDebug("[ChatComposer] StartVoiceRecordingAsync — recording started");
        }
        catch (InvalidOperationException exception)
        {
            // Module not loaded yet, silently ignore
            if (exception.Message.Contains("JavaScript module not available"))
            {
                Logger.LogWarning("[ChatComposer] StartVoiceRecordingAsync — JS module not available yet");
                return;
            }
            Logger.LogError(exception, "[ChatComposer] StartVoiceRecordingAsync failed");
            await Message.ErrorAsync(L["Composer:MicrophoneUnavailable"]);
        }
        catch (JSException exception)
        {
            _isRecordingVoice = false;
            Logger.LogError(exception, "[ChatComposer] StartVoiceRecordingAsync JS error");
            var message = exception.Message switch
            {
                var value when value.Contains("CHAT_MICROPHONE_NOT_FOUND", StringComparison.Ordinal) =>
                    L["Composer:MicrophoneNotFound"].Value,
                var value when value.Contains("CHAT_MICROPHONE_PERMISSION_DENIED", StringComparison.Ordinal) =>
                    L["Composer:MicrophonePermissionDenied"].Value,
                var value when value.Contains("CHAT_MICROPHONE_IN_USE", StringComparison.Ordinal) =>
                    L["Composer:MicrophoneInUse"].Value,
                var value when value.Contains("CHAT_MICROPHONE_INSECURE_CONTEXT", StringComparison.Ordinal) =>
                    L["Composer:MicrophoneInsecureContext"].Value,
                _ => L["Composer:MicrophoneUnavailable"].Value
            };
            _voiceError = message;
            await Message.ErrorAsync(message);
        }
    }

    protected async Task StopVoiceRecordingAsync()
    {
        Logger.LogDebug("[ChatComposer] StopVoiceRecordingAsync invoked (SessionId={SessionId})", SessionId);

        try
        {
            var preview = await ComposerJs.StopVoiceRecordingAsync();
            _isRecordingVoice = false;
            Logger.LogDebug(
                "[ChatComposer] StopVoiceRecordingAsync — preview size={Size} duration={Duration}s",
                preview.Size,
                preview.DurationSeconds);

            if (preview.Size == 0 || string.IsNullOrWhiteSpace(preview.ObjectUrl))
            {
                return;
            }

            _pendingItems.RemoveAll(item => item.Kind == ChatComposerPendingKind.Voice);
            _pendingItems.Add(new ChatComposerPendingItem
            {
                Kind = ChatComposerPendingKind.Voice,
                PreviewObjectUrl = preview.ObjectUrl,
                DurationSeconds = preview.DurationSeconds,
                MimeType = preview.MimeType,
                Label = FormatVoiceDuration(preview.DurationSeconds)
            });

            DraftMetadata = ChatMessageMetadata.CreateVoice(preview.DurationSeconds, preview.MimeType);
            await DraftMetadataChanged.InvokeAsync(DraftMetadata);
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("JavaScript module not available"))
        {
            _isRecordingVoice = false;
            Logger.LogWarning("[ChatComposer] StopVoiceRecordingAsync — JS module not available yet");
        }
        catch (JSException exception)
        {
            _isRecordingVoice = false;
            Logger.LogError(exception, "[ChatComposer] StopVoiceRecordingAsync JS error");
            await HandleErrorAsync(exception);
        }
        catch (Exception exception)
        {
            _isRecordingVoice = false;
            Logger.LogError(exception, "[ChatComposer] StopVoiceRecordingAsync failed");
            await HandleErrorAsync(exception);
        }
    }

    protected async Task CancelVoiceRecordingAsync()
    {
        _isRecordingVoice = false;
        await ComposerJs.CancelVoiceRecordingAsync();
        await DiscardLocalVoicePreviewAsync();
    }

    protected async Task RemovePendingItemAsync(ChatComposerPendingItem item)
    {
        _pendingItems.Remove(item);

        if (item.FileId.HasValue)
        {
            DraftAttachmentFileIds.Remove(item.FileId.Value);
            await DraftAttachmentFileIdsChanged.InvokeAsync(DraftAttachmentFileIds);
        }

        if (item.Kind == ChatComposerPendingKind.Voice && item.IsLocalPreview)
        {
            await ComposerJs.DiscardVoicePreviewAsync();
        }

        if (item.Kind == ChatComposerPendingKind.Location || item.Kind == ChatComposerPendingKind.Voice)
        {
            DraftMetadata = null;
            await DraftMetadataChanged.InvokeAsync(null);
        }
    }

    protected async Task SendAsync()
    {
        if (!CanSend)
        {
            return;
        }

        // A send is already awaiting the host. Keep this text and persist it
        // as soon as that call returns. Returning here used to drop it.
        if (_isBusy)
        {
            QueueFollowUp();
            return;
        }

        // Closed sessions and the in-flight HTTP latch still block a new keystroke.
        // A follow-up already taken from the user is flushed even if that latch is set.
        // IsSending on an assistant turn does not block: the session lane answers in order.
        if (!_flushingFollowUp && (IsDisabled || (IsSending && !HoldDraftUntilResponse)))
        {
            return;
        }

        _sendDepth++;
        _isBusy = true;
        var persistThenClear = Profile == ChatComposerProfile.LiveChatVisitor && !HoldDraftUntilResponse;
        var sendSucceeded = false;
        try
        {
            var shouldSend = await MaterializeLocalVoiceAsync();
            if (!shouldSend || !CanSend)
            {
                return;
            }

            var request = new ChatComposerSendRequest
            {
                Body = _draft.Trim(),
                AttachmentFileIds = new List<Guid>(DraftAttachmentFileIds),
                Metadata = ResolveSendMetadata(),
                IsInternal = IsInternalNote
            };

            var holdDraft = HoldDraftUntilResponse;
            if (holdDraft)
            {
                _holdDraftForResponse = true;
                _heldSessionId = SessionId;
            }
            else if (!persistThenClear)
            {
                _draft = string.Empty;
                _lastParentDraft = string.Empty;
            }

            _pendingItems.Clear();
            DraftAttachmentFileIds.Clear();
            DraftMetadata = null;

            if (!holdDraft && !persistThenClear)
            {
                await DraftMessageChanged.InvokeAsync(_draft);
            }

            await DraftAttachmentFileIdsChanged.InvokeAsync(DraftAttachmentFileIds);
            await DraftMetadataChanged.InvokeAsync(null);
            if (IsInternalNote)
            {
                await IsInternalNoteChanged.InvokeAsync(false);
            }

            await OnSend.InvokeAsync(request);
            sendSucceeded = true;
        }
        catch (Exception exception)
        {
            _holdDraftForResponse = false;
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isBusy = false;
            _sendDepth--;
            if (_sendDepth == 0)
            {
                // Stop keeps the draft, the same way a failed turn does.
                // A completed turn still clears it so the next message can be typed.
                if (_stoppedThisSend)
                {
                    _holdDraftForResponse = false;
                    _stoppedThisSend = false;
                }
                else if (_holdDraftForResponse)
                {
                    ClearHeldDraft();
                    await NotifyDraftClearedAsync();
                }
                else if (persistThenClear && sendSucceeded)
                {
                    ClearHeldDraft();
                    await NotifyDraftClearedAsync();
                }

                await FlushFollowUpAsync();
            }

            // A host StateHasChanged during OnSend renders this composer while _isBusy
            // and the held draft are still set. Render again after those latches drop
            // so the shell's IsSending parameter becomes false.
            await InvokeAsync(StateHasChanged);
        }
    }

    private void QueueFollowUp()
    {
        _followUps.Enqueue(new ChatComposerSendRequest
        {
            Body = _draft.Trim(),
            AttachmentFileIds = new List<Guid>(DraftAttachmentFileIds),
            Metadata = ResolveSendMetadata(),
            IsInternal = IsInternalNote
        });
        _draft = string.Empty;
        _lastParentDraft = string.Empty;
        _pendingItems.Clear();
        DraftAttachmentFileIds.Clear();
        DraftMetadata = null;
        _notifyDraftCleared = true;
    }

    private async Task FlushFollowUpAsync()
    {
        if (_followUps.Count == 0 || _isBusy)
        {
            return;
        }

        var next = _followUps.Dequeue();
        _draft = next.Body;
        DraftAttachmentFileIds.Clear();
        DraftAttachmentFileIds.AddRange(next.AttachmentFileIds);
        DraftMetadata = next.Metadata;
        if (next.IsInternal)
        {
            IsInternalNote = true;
        }

        _flushingFollowUp = true;
        try
        {
            await NotifyDraftClearedAsync();
            await SendAsync();
        }
        finally
        {
            _flushingFollowUp = false;
        }
    }

    private void ClearHeldDraft()
    {
        _holdDraftForResponse = false;
        _draft = string.Empty;
        // Match the empty value we publish. Remembering the previous parent
        // text made the next render treat that clear as a new draft and wipe
        // a follow-up the user had already started.
        _lastParentDraft = string.Empty;
        _notifyDraftCleared = true;
    }

    private async Task NotifyDraftClearedAsync()
    {
        if (!_notifyDraftCleared)
        {
            return;
        }

        _notifyDraftCleared = false;
        await DraftMessageChanged.InvokeAsync(string.Empty);
    }

    /// <summary>
    /// Promotes a browser-held voice preview into either an uploaded attachment
    /// (direct/group) or approved transcript text (assistant). Returns false when
    /// an assistant recording was transcribed into the draft for review.
    /// </summary>
    protected virtual async Task<bool> MaterializeLocalVoiceAsync()
    {
        var voice = _pendingItems.FirstOrDefault(item =>
            item.Kind == ChatComposerPendingKind.Voice && item.IsLocalPreview);
        if (voice == null)
        {
            return true;
        }

        if (SessionId == null)
        {
            return false;
        }

        var recording = await ComposerJs.ReadVoicePreviewAsync();
        if (recording.Size == 0)
        {
            return false;
        }

        var bytes = Convert.FromBase64String(recording.Base64);
        var mimeType = string.IsNullOrWhiteSpace(recording.MimeType) ? voice.MimeType : recording.MimeType;
        var extension = mimeType.Contains("webm", StringComparison.OrdinalIgnoreCase) ? "webm" : "ogg";
        var fileName = $"voice_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{extension}";

        if (IsAssistantConversation)
        {
            var transcript = await UploadAppService.TranscribeAsync(new ChatComposerTranscribeInput
            {
                SessionId = SessionId.Value,
                FileName = fileName,
                MimeType = mimeType,
                Content = bytes
            });

            if (string.IsNullOrWhiteSpace(transcript.Text))
            {
                await Message.ErrorAsync(L["Composer:TranscriptionFailed"]);
                return false;
            }

            _draft = string.IsNullOrWhiteSpace(_draft)
                ? transcript.Text
                : _draft.Trim() + Environment.NewLine + transcript.Text;
            _pendingItems.Remove(voice);
            DraftMetadata = null;
            await DraftMessageChanged.InvokeAsync(_draft);
            await DraftMetadataChanged.InvokeAsync(null);
            await ComposerJs.DiscardVoicePreviewAsync();
            return false;
        }

        var uploaded = await UploadAppService.UploadAsync(new ChatComposerUploadInput
        {
            SessionId = SessionId.Value,
            FileName = fileName,
            MimeType = mimeType,
            Content = bytes,
            IsVoiceRecording = true,
            AnonymousVisitorId = AnonymousVisitorId
        });

        voice.FileId = uploaded.Id;
        voice.PreviewObjectUrl = null;
        DraftAttachmentFileIds.Add(uploaded.Id);
        await DraftAttachmentFileIdsChanged.InvokeAsync(DraftAttachmentFileIds);

        DraftMetadata = ChatMessageMetadata.CreateVoice(voice.DurationSeconds, mimeType);
        await DraftMetadataChanged.InvokeAsync(DraftMetadata);
        await ComposerJs.DiscardVoicePreviewAsync();
        return true;
    }

    protected static string FormatVoiceDuration(int durationSeconds)
    {
        var seconds = Math.Max(0, durationSeconds);
        return $"{seconds / 60}:{seconds % 60:D2}";
    }

    protected async Task DiscardLocalVoicePreviewAsync()
    {
        var removed = _pendingItems.RemoveAll(item =>
            item.Kind == ChatComposerPendingKind.Voice && item.IsLocalPreview);
        await ComposerJs.DiscardVoicePreviewAsync();

        if (removed > 0)
        {
            DraftMetadata = null;
            await DraftMetadataChanged.InvokeAsync(null);
        }
    }

    protected virtual async Task UploadFromInputAsync(ElementReference inputRef, string kind)
    {
        Logger.LogDebug("[ChatComposer] UploadFromInputAsync invoked (kind={Kind}, SessionId={SessionId})", kind, SessionId);

        if (SessionId == null)
        {
            Logger.LogDebug("[ChatComposer] UploadFromInputAsync skipped — no session");
            return;
        }

        _isBusy = true;
        try
        {
            var files = await ComposerJs.ReadInputFilesAsync(inputRef);
            Logger.LogDebug("[ChatComposer] UploadFromInputAsync read {Count} file(s) from input", files.Length);
            if (files.Length == 0)
            {
                return;
            }

            foreach (var file in files)
            {
                // Convert base64 to bytes
                var bytes = Convert.FromBase64String(file.Base64);

                var result = await UploadAppService.UploadAsync(new ChatComposerUploadInput
                {
                    SessionId = SessionId.Value,
                    FileName = file.Name,
                    MimeType = file.Type,
                    Content = bytes,
                    IsVoiceRecording = false,
                    AnonymousVisitorId = AnonymousVisitorId
                });

                DraftAttachmentFileIds.Add(result.Id);
                _pendingItems.Add(new ChatComposerPendingItem
                {
                    Kind = kind == "photo" ? ChatComposerPendingKind.Photo : ChatComposerPendingKind.Document,
                    FileId = result.Id,
                    Label = file.Name
                });
            }

            await DraftAttachmentFileIdsChanged.InvokeAsync(DraftAttachmentFileIds);
            Logger.LogDebug("[ChatComposer] UploadFromInputAsync completed (kind={Kind})", kind);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "[ChatComposer] UploadFromInputAsync failed (kind={Kind})", kind);
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isBusy = false;
        }
    }

    protected override async Task HandleErrorAsync(Exception exception)
    {
        var presentation = ChatClientError.Present(exception, ChatClientError.Combine(L));
        if (presentation.LogException)
        {
            Logger.LogError(
                exception,
                "Chat composer failed. CorrelationId={CorrelationId}",
                presentation.CorrelationId);
        }

        await Message.ErrorAsync(presentation.Message);
    }

    protected void SyncPendingItemsFromParameters()
    {
        if (_pendingItems.Count > 0)
        {
            return;
        }

        foreach (var fileId in DraftAttachmentFileIds)
        {
            _pendingItems.Add(new ChatComposerPendingItem
            {
                Kind = ChatComposerPendingKind.Document,
                FileId = fileId,
                Label = fileId.ToString("N")[..8]
            });
        }

        if (DraftMetadata?.ContentKind == ChatMessageContentKind.Location)
        {
            _pendingItems.Add(new ChatComposerPendingItem
            {
                Kind = ChatComposerPendingKind.Location,
                Label = DraftMetadata.Location?.Label ?? L["Composer:LocationShared"]
            });
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (ComposerJs != null)
        {
            try
            {
                await ComposerJs.CancelVoiceRecordingAsync();
            }
            catch (JSDisconnectedException)
            {
            }
            catch (TaskCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
                Logger.LogDebug("[ChatComposer] Voice cleanup skipped because JS interop was already disposed");
            }

            try
            {
                await ComposerJs.DiscardVoicePreviewAsync();
            }
            catch (JSDisconnectedException)
            {
            }
            catch (TaskCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
                Logger.LogDebug("[ChatComposer] Voice preview cleanup skipped because JS interop was already disposed");
            }
        }
    }

    protected virtual ChatMessageMetadataModel? ResolveSendMetadata()
    {
        if (DraftMetadata != null)
        {
            return DraftMetadata;
        }

        var voice = _pendingItems.FirstOrDefault(item => item.Kind == ChatComposerPendingKind.Voice);
        if (voice == null)
        {
            return null;
        }

        var mimeType = string.IsNullOrWhiteSpace(voice.MimeType)
            ? "audio/webm"
            : voice.MimeType;
        return ChatMessageMetadata.CreateVoice(voice.DurationSeconds, mimeType);
    }
}

public enum ChatComposerPendingKind
{
    Text,
    Photo,
    Document,
    Location,
    Voice
}

public sealed class ChatComposerPendingItem
{
    public ChatComposerPendingKind Kind { get; set; }

    public Guid? FileId { get; set; }

    public string Label { get; set; } = string.Empty;

    public string? PreviewObjectUrl { get; set; }

    public int DurationSeconds { get; set; }

    public string MimeType { get; set; } = string.Empty;

    public bool IsLocalPreview =>
        !string.IsNullOrWhiteSpace(PreviewObjectUrl) && !FileId.HasValue;
}
