using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatMessageTimeline : ChatAssistantProgressComponentBase, IAsyncDisposable
{
    // Scroll container for the message list. Owned by this component so every consumer
    // (visitor chat, inbox, operator console, hooshvare drawer) gets consistent auto-scroll.
    //
    // IMPORTANT: inject the JS interop via Blazor [Inject] (renderer/circuit scope), NOT
    // LazyGetRequiredService. SufiComponentBase is an OwningComponentBase whose child scope
    // gives an IJSRuntime that is NOT the live SignalR circuit one, so interop would throw
    // "JavaScript interop calls cannot be issued ... statically rendered". [Inject] resolves
    // the scoped service with the live RemoteJSRuntime (same convention as ChatComposer).
    [Inject]
    protected ChatMessageTimelineJsInterop TimelineJs { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private ElementReference _messagesElement;

    // Tracks the rendered message count to detect new messages between renders.
    private int _lastRenderedMessageCount = -1;

    // True until the first successful scroll-to-bottom after data binds, so the
    // conversation always opens at the newest message instead of the start.
    private bool _pendingInitialScroll = true;

    private bool _autoScrollInstalled;
    private bool _lastWaitingForAi;
    private int _lastProgressStepCount;
    private string _lastProgressFingerprint = string.Empty;
    private double _lastScrollHeight;
    private Guid? _copiedMessageId;
    private CancellationTokenSource? _copiedFeedbackCts;
    private ChatMessengerState? _subscribedMessengerState;
    private string _lastEmptyLogKey = string.Empty;

    [Parameter]
    public IEnumerable<ChatMessageDto> Messages { get; set; } = Enumerable.Empty<ChatMessageDto>();

    [Parameter]
    public EventCallback<AnswerChatQuestionCardInput> OnAnswerQuestion { get; set; }

    /// <summary>
    /// Live messenger state. When set, the timeline reads <see cref="ChatMessengerState.Messages"/>
    /// and waiting from this instance instead of a possibly stale <see cref="Messages"/> parameter.
    /// </summary>
    [Parameter]
    public ChatMessengerState? MessengerState { get; set; }

    [Parameter]
    public int TranscriptVersion { get; set; }

    /// <summary>
    /// Presentation items. When set, takes precedence over <see cref="Messages"/>.
    /// </summary>
    [Parameter]
    public IEnumerable<ChatTimelineMessage>? Items { get; set; }

    [Parameter]
    public ChatTimelineLayoutKind Layout { get; set; } = ChatTimelineLayoutKind.Auto;

    [Parameter]
    public string? EmptyText { get; set; }

    [Parameter]
    public string? LoadingText { get; set; }

    [Parameter]
    public ChatSessionDto? Session { get; set; }

    /// <summary>Anonymous visitor token for attachment reads on this visitor's own session.</summary>
    [Parameter]
    public string? VisitorToken { get; set; }

    [Parameter]
    public new bool IsLoading { get; set; }
    [Parameter]
    public bool IsWaitingForAiResponse { get; set; }

    /// <summary>
    /// Prefer live messenger state when it carries messages, or when the caller did not
    /// pass a <see cref="Messages"/> list. An empty non-null state must not hide parameter messages
    /// (LiveChat stage #386: StateCount=0 with ParameterCount matching sends).
    /// </summary>
    protected bool PreferMessengerStateMessages =>
        MessengerState != null &&
        (MessengerState.Messages.Count > 0 || Messages == null || !Messages.Any());

    protected bool EffectiveWaitingForAiResponse =>
        PreferMessengerStateMessages
            ? MessengerState!.IsWaitingForAiResponse
            : IsWaitingForAiResponse;

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public RenderFragment<ChatMessageDto>? MessageActions { get; set; }

    [Parameter]
    public RenderFragment<ChatTimelineMessage>? ItemActions { get; set; }

    [Parameter]
    public EventCallback<ChatQuestionCardAnswer> OnQuestionAnswered { get; set; }

    [Parameter]
    public RenderFragment<ChatTimelineMessage>? ItemBody { get; set; }

    [Parameter]
    public Func<ChatMessageDto, Type?>? MessageContentTypeResolver { get; set; }

    [Parameter]
    public Func<ChatMessageDto, Dictionary<string, object>>? MessageContentParametersResolver { get; set; }

    [Parameter]
    public Func<ChatMessageDto, bool>? HideDefaultBodyResolver { get; set; }

    [Parameter]
    public Func<ChatMessageDto, bool>? FullWidthMessageResolver { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        // Auto-scroll is only meaningful on an interactive circuit; skip during prerender.
        if (!IsInteractive)
        {
            return;
        }

        // The scroll container only exists when messages are rendered (not loading/empty).
        var currentCount = GetMessageCount();
        var hasMessagesContainer = !IsLoading && (currentCount > 0 || EffectiveWaitingForAiResponse);
        if (!hasMessagesContainer)
        {
            _lastRenderedMessageCount = currentCount;
            _lastWaitingForAi = EffectiveWaitingForAiResponse;
            return;
        }

        if (!_autoScrollInstalled)
        {
            await TimelineJs.EnsureAutoScrollAsync(_messagesElement);
            _autoScrollInstalled = true;
        }

        // Force-scroll to the bottom on the first interactive render with messages, and whenever
        // messages are (re)loaded from the backend (count resets). This makes the timeline always
        // open at the newest message instead of the conversation start.
        var messagesReloaded = currentCount < _lastRenderedMessageCount;
        var waitingChanged = EffectiveWaitingForAiResponse != _lastWaitingForAi;
        var progressSnapshot = GetProgressSnapshot();
        var progressFingerprint = BuildProgressFingerprint(progressSnapshot);
        var progressChanged = progressSnapshot.Count != _lastProgressStepCount ||
                              !string.Equals(progressFingerprint, _lastProgressFingerprint, StringComparison.Ordinal);
        _lastWaitingForAi = EffectiveWaitingForAiResponse;
        _lastProgressStepCount = progressSnapshot.Count;
        _lastProgressFingerprint = progressFingerprint;

        if (_pendingInitialScroll || messagesReloaded)
        {
            await TimelineJs.ScrollToBottomAsync(_messagesElement);
            _pendingInitialScroll = false;
            _lastRenderedMessageCount = currentCount;
            await CaptureScrollMetricsAsync();
            return;
        }

        // New message, thinking indicator, or content change while pinned:
        // force when waiting toggles; otherwise use growth-aware near-bottom check.
        if (currentCount > _lastRenderedMessageCount || waitingChanged || progressChanged)
        {
            if (EffectiveWaitingForAiResponse || waitingChanged || progressChanged)
            {
                await TimelineJs.ScrollToBottomAsync(_messagesElement);
            }
            else
            {
                await TimelineJs.ScrollToBottomIfNearAsync(
                    _messagesElement,
                    thresholdPx: 140,
                    previousScrollHeight: _lastScrollHeight);
            }
        }

        _lastRenderedMessageCount = currentCount;
        await CaptureScrollMetricsAsync();
    }

    private async Task CaptureScrollMetricsAsync()
    {
        var metrics = await TimelineJs.GetScrollMetricsAsync(_messagesElement);
        _lastScrollHeight = metrics.ScrollHeight;
    }

    protected virtual int GetMessageCount()
    {
        return GetTimelineMessages().Count;
    }

    protected virtual IReadOnlyList<ChatTimelineMessage> GetTimelineMessages()
    {
        var dtoSource = PreferMessengerStateMessages
            ? MessengerState!.Messages
            : Messages ?? Enumerable.Empty<ChatMessageDto>();
        var fromDto = dtoSource.Select(ChatTimelineMessage.FromChatMessage).ToList();

        // An empty Items enumerable must not hide a live messenger transcript.
        if (Items != null)
        {
            var fromItems = Items as IReadOnlyList<ChatTimelineMessage> ?? Items.ToList();
            if (fromItems.Count > 0 || fromDto.Count == 0)
            {
                return fromItems;
            }
        }

        return fromDto;
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        SubscribeMessengerState();
    }

    private void SubscribeMessengerState()
    {
        if (ReferenceEquals(_subscribedMessengerState, MessengerState))
        {
            return;
        }

        if (_subscribedMessengerState != null)
        {
            _subscribedMessengerState.StateChanged -= OnMessengerStateChanged;
        }

        _subscribedMessengerState = MessengerState;
        if (_subscribedMessengerState != null)
        {
            _subscribedMessengerState.StateChanged += OnMessengerStateChanged;
        }
    }

    private void OnMessengerStateChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    protected void LogEmptyTimeline()
    {
        var source = PreferMessengerStateMessages
            ? MessengerState!.Messages
            : Messages;
        var last = source?.LastOrDefault();
        var key = string.Join(
            '|',
            Session?.Id,
            source is ICollection<ChatMessageDto> collection ? collection.Count : source?.Count() ?? 0,
            EffectiveWaitingForAiResponse,
            last?.Id);
        if (string.Equals(key, _lastEmptyLogKey, StringComparison.Ordinal))
        {
            return;
        }

        _lastEmptyLogKey = key;
        Logger.LogWarning(
            "Chat timeline empty. SessionId={SessionId} ParameterCount={ParameterCount} StateCount={StateCount} TranscriptVersion={TranscriptVersion} Waiting={Waiting} LastId={LastId} LastKind={LastKind} LastBodyLength={LastBodyLength}",
            Session?.Id ?? MessengerState?.SelectedSessionId,
            Messages?.Count() ?? 0,
            MessengerState?.Messages.Count ?? -1,
            TranscriptVersion,
            EffectiveWaitingForAiResponse,
            last?.Id,
            last?.SenderKind,
            last?.Body?.Length ?? 0);
    }

    /// <summary>
    /// Text direction from the active UI culture for message content and support layouts.
    /// </summary>
    protected string DocumentDirection =>
        CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? "rtl" : "ltr";

    /// <summary>
    /// Peer chats use LTR on the messages column so physical left/right alignment stays stable in RTL locales.
    /// </summary>
    protected string GetMessagesDirection() =>
        EffectiveLayout == ChatTimelineLayoutKind.Peer ? "ltr" : DocumentDirection;

    /// <summary>
    /// Agent desk follows the UI direction. <c>auto</c> is coerced to LTR by the document renderer,
    /// which pins Persian replies to the left. Peer and CMS assistant bubbles keep per-block auto.
    /// </summary>
    protected string GetAssistantDocumentDirection() =>
        UseAssistantLayout ? DocumentDirection : "auto";

    /// <summary>
    /// DM, group, and assistant/hooshvare chats use peer alignment (own right / others left).
    /// Support and operator inboxes keep role-based layout. Comment threads stay start-aligned.
    /// </summary>
    protected ChatTimelineLayoutKind EffectiveLayout
    {
        get
        {
            if (Layout != ChatTimelineLayoutKind.Auto)
            {
                return Layout;
            }

            return Session?.ConversationKind is ConversationKind.Direct
                or ConversationKind.Group
                or ConversationKind.Assistant
                ? ChatTimelineLayoutKind.Peer
                : ChatTimelineLayoutKind.Support;
        }
    }

    protected bool UsePeerParticipantLayout =>
        EffectiveLayout == ChatTimelineLayoutKind.Peer;

    protected bool UseCommentLayout =>
        EffectiveLayout == ChatTimelineLayoutKind.Comment;

    protected bool UseAssistantLayout =>
        EffectiveLayout == ChatTimelineLayoutKind.Assistant;

    protected bool IsGroupChat => Session?.ConversationKind == ConversationKind.Group;

    protected virtual string GetTimelineClass()
    {
        var classes = new List<string>();

        if (!string.IsNullOrWhiteSpace(Class))
        {
            classes.Add(Class!);
        }

        if (UseAssistantLayout)
        {
            classes.Add("chat-message-timeline--assistant");
        }
        else if (UsePeerParticipantLayout)
        {
            classes.Add("chat-message-timeline--peer");
        }
        else if (UseCommentLayout)
        {
            classes.Add("chat-message-timeline--comment");
        }

        return string.Join(' ', classes);
    }

    protected virtual string GetSenderLabel(ChatTimelineMessage message)
    {
        if (!string.IsNullOrWhiteSpace(message.SenderDisplayName))
        {
            return message.SenderDisplayName;
        }

        if (UsePeerParticipantLayout)
        {
            var displayName = ResolveSenderDisplayName(message);
            return !displayName.IsNullOrWhiteSpace()
                ? displayName
                : L["Messenger:Sender:Participant"];
        }

        // Support / operator inbox: visitor messages must not read as "You" (HDL-15).
        // The visitor widget still uses Messenger:Sender:Visitor ("You") for own messages.
        if (message.SenderKind == ChatMessageSenderKind.Visitor && !IsOwnMessage(message))
        {
            var visitorName = ResolveSenderDisplayName(message);
            if (!visitorName.IsNullOrWhiteSpace())
            {
                return visitorName!;
            }

            var guest = Session?.Participants.FirstOrDefault(item =>
                item.LeftAt == null
                && item.ParticipantKind == ChatMessageSenderKind.Visitor);
            if (!string.IsNullOrWhiteSpace(guest?.DisplayName))
            {
                return guest.DisplayName!;
            }

            return L["Messenger:Sender:Guest"];
        }

        return L[$"Messenger:Sender:{message.SenderKind}"];
    }

    protected virtual string GetSenderClass(ChatTimelineMessage message)
    {
        if (UseAssistantLayout)
        {
            return message.SenderKind switch
            {
                ChatMessageSenderKind.System => "system",
                ChatMessageSenderKind.Assistant => "assistant",
                _ => "prompt"
            };
        }

        if (UseCommentLayout)
        {
            return message.SenderKind == ChatMessageSenderKind.System ? "system" : "theirs";
        }

        if (UsePeerParticipantLayout)
        {
            if (message.SenderKind == ChatMessageSenderKind.System)
            {
                return "system";
            }

            if (message.SenderKind == ChatMessageSenderKind.Assistant)
            {
                return "assistant";
            }

            return IsOwnMessage(message) ? "mine" : "theirs";
        }

        return message.SenderKind switch
        {
            ChatMessageSenderKind.Visitor => "visitor",
            ChatMessageSenderKind.Operator => "operator",
            ChatMessageSenderKind.Assistant => "ai",
            ChatMessageSenderKind.System => "system",
            _ => "default"
        };
    }

    protected virtual bool ShouldShowSenderHeader(ChatTimelineMessage message) =>
        ShouldShowSenderHeader(message, previous: null);

    protected virtual bool ShouldShowSenderHeader(ChatTimelineMessage message, ChatTimelineMessage? previous)
    {
        if (UseAssistantLayout || IsSameGroup(message, previous))
        {
            return false;
        }

        if (UsePeerParticipantLayout)
        {
            return IsGroupChat
                   && !IsOwnMessage(message)
                   && message.SenderKind != ChatMessageSenderKind.System;
        }

        if (UseCommentLayout)
        {
            return message.SenderKind != ChatMessageSenderKind.System;
        }

        return message.SenderKind != ChatMessageSenderKind.System;
    }

    protected virtual bool ShouldShowTimestamp(ChatTimelineMessage message, ChatTimelineMessage? next)
    {
        if (message.SenderKind == ChatMessageSenderKind.System)
        {
            return false;
        }

        return !IsSameGroup(message, next);
    }

    protected virtual bool IsNewDay(ChatTimelineMessage current, ChatTimelineMessage? previous)
    {
        if (previous == null)
        {
            return true;
        }

        return GetDisplayDateTime(current.CreationTime).Date != GetDisplayDateTime(previous.CreationTime).Date;
    }

    protected virtual bool IsSameGroup(ChatTimelineMessage current, ChatTimelineMessage? other)
    {
        if (other == null)
        {
            return false;
        }

        if (current.SenderKind != other.SenderKind
            || current.SenderUserId != other.SenderUserId
            || current.IsInternal != other.IsInternal
            || GetSenderClass(current) != GetSenderClass(other))
        {
            return false;
        }

        var currentTime = GetDisplayDateTime(current.CreationTime);
        var otherTime = GetDisplayDateTime(other.CreationTime);
        if (currentTime.Date != otherTime.Date)
        {
            return false;
        }

        return Math.Abs((currentTime - otherTime).TotalMinutes) < 5;
    }

    protected virtual string FormatDayHeading(DateTime dateTime)
    {
        var displayDate = GetDisplayDateTime(dateTime).Date;
        var today = GetDisplayDateTime(Clock.Now).Date;
        if (displayDate == today)
        {
            return $"{L["Messenger:Today"]} ({UserTimeZoneDisplay.ShortLabel(DisplayZone)})";
        }

        if (displayDate == today.AddDays(-1))
        {
            return L["Messenger:Yesterday"];
        }

        return ChatDisplayDigits.Localize(displayDate.ToString("D"));
    }

    protected virtual string GetBubbleClass(ChatTimelineMessage message)
    {
        var classes = new List<string> { "chat-message-timeline__bubble" };

        if (IsAssistantMessage(message))
        {
            classes.Add("chat-message-timeline__bubble--assistant");
        }

        if (message.IsInternal)
        {
            classes.Add("chat-message-timeline__bubble--internal");
        }

        if (IsFullWidthMessage(message))
        {
            classes.Add("chat-message-timeline__bubble--full");
        }

        return string.Join(' ', classes);
    }

    protected virtual string GetBubblePadding(ChatTimelineMessage message)
    {
        if (IsAssistantMessage(message))
        {
            return "4px 2px";
        }

        return UseAssistantLayout ? "8px 12px" : "10px 14px";
    }

    protected virtual string GetMessageContainerClass(
        ChatTimelineMessage message,
        ChatTimelineMessage? previous = null,
        ChatTimelineMessage? next = null)
    {
        var classes = new List<string>
        {
            "chat-message-timeline__message",
            $"chat-message-timeline__message--{GetSenderClass(message)}"
        };

        if (message.IsInternal)
        {
            classes.Add("chat-message-timeline__message--internal");
        }

        if (!UseAssistantLayout && (IsFullWidthMessage(message) || IsAssistantMessage(message)))
        {
            classes.Add("chat-message-timeline__message--full");
        }

        if (IsSameGroup(message, previous))
        {
            classes.Add("chat-message-timeline__message--group-continued");
        }
        else
        {
            classes.Add("chat-message-timeline__message--group-start");
        }

        if (!IsSameGroup(message, next))
        {
            classes.Add("chat-message-timeline__message--group-end");
        }

        return string.Join(' ', classes);
    }

    protected virtual bool ShouldHideDefaultBody(ChatTimelineMessage message) =>
        ItemBody != null
        || (TryGetChatMessage(message, out var dto) && HideDefaultBodyResolver?.Invoke(dto) == true);

    protected virtual bool IsAssistantMessage(ChatTimelineMessage message) =>
        message.SenderKind == ChatMessageSenderKind.Assistant;

    protected virtual bool IsFullWidthMessage(ChatTimelineMessage message) =>
        (TryGetChatMessage(message, out var dto) && FullWidthMessageResolver?.Invoke(dto) == true)
        || IsAssistantMessage(message);

    protected virtual Type? GetDynamicMessageContentType(ChatTimelineMessage message) =>
        TryGetChatMessage(message, out var dto) ? MessageContentTypeResolver?.Invoke(dto) : null;

    protected virtual Dictionary<string, object>? GetDynamicMessageContentParameters(ChatTimelineMessage message) =>
        TryGetChatMessage(message, out var dto) ? MessageContentParametersResolver?.Invoke(dto) : null;

    protected virtual string? GetBubbleBackground(ChatTimelineMessage message)
    {
        // Assistant replies are document-style (no bubble fill), like ChatGPT.
        if (message.IsInternal)
        {
            return "color-mix(in srgb, var(--sb-color-warning, #d97706) 16%, var(--sb-color-surface, transparent))";
        }

        if (IsAssistantMessage(message) || message.SenderKind == ChatMessageSenderKind.System)
        {
            return "transparent";
        }

        if (UseAssistantLayout)
        {
            return "var(--sb-color-surface-variant, var(--sb-color-surface))";
        }

        if (!UsePeerParticipantLayout)
        {
            return null;
        }

        return IsOwnMessage(message)
            ? "var(--sb-color-primary)"
            : "var(--sb-color-surface-variant)";
    }

    protected virtual bool IsSupportBubbleOutlined(ChatTimelineMessage message)
    {
        if (IsAssistantMessage(message) || message.SenderKind == ChatMessageSenderKind.System || UseAssistantLayout)
        {
            return false;
        }

        return !UsePeerParticipantLayout || !IsOwnMessage(message);
    }

    protected static SbColor GetSenderChipColor(ChatTimelineMessage message) => message.SenderKind switch
    {
        ChatMessageSenderKind.Visitor => SbColor.Warning,
        ChatMessageSenderKind.Operator => SbColor.Info,
        ChatMessageSenderKind.Assistant => SbColor.Primary,
        ChatMessageSenderKind.System => SbColor.Muted,
        _ => SbColor.Default
    };

    protected virtual bool IsOwnMessage(ChatTimelineMessage message)
    {
        if (message.IsOwn.HasValue)
        {
            return message.IsOwn.Value;
        }

        if (message.SenderKind is ChatMessageSenderKind.Assistant or ChatMessageSenderKind.System)
        {
            return false;
        }

        var currentUserId = AuthenticatedUserId ?? CurrentUser.Id;
        if (!currentUserId.HasValue)
        {
            return false;
        }

        if (message.SenderUserId.HasValue)
        {
            return message.SenderUserId.Value == currentUserId.Value;
        }

        // Hooshvare/assistant sessions persist AI replies with the requesting user's audit id.
        // Only explicit participant sends (SenderUserId) should align as "mine" there.
        if (Session?.ConversationKind == ConversationKind.Assistant)
        {
            return false;
        }

        return message.CreatorId.HasValue && message.CreatorId.Value == currentUserId.Value;
    }

    protected virtual string? ResolveSenderDisplayName(ChatTimelineMessage message)
    {
        if (!string.IsNullOrWhiteSpace(message.SenderDisplayName))
        {
            return message.SenderDisplayName;
        }

        if (!message.SenderUserId.HasValue || Session == null)
        {
            return null;
        }

        var participant = Session.Participants.FirstOrDefault(item =>
            item.UserId == message.SenderUserId && item.LeftAt == null);

        return participant?.DisplayName;
    }

    protected static IReadOnlyList<(string Title, string Url)> GetWebSources(ChatTimelineMessage message)
    {
        if (!TryGetChatMessage(message, out var dto) || !dto.ExtraProperties.TryGetValue("webSources", out var raw)) return [];
        try
        {
            var array = System.Text.Json.JsonSerializer.SerializeToElement(raw);
            var result = new List<(string, string)>();
            if (array.ValueKind != System.Text.Json.JsonValueKind.Array) return result;
            foreach (var item in array.EnumerateArray().Take(10))
            {
                if ((!item.TryGetProperty("Url", out var urlValue) && !item.TryGetProperty("url", out urlValue)) || (!item.TryGetProperty("Title", out var titleValue) && !item.TryGetProperty("title", out titleValue))) continue;
                var url = urlValue.GetString();
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0) continue;
                result.Add((titleValue.GetString() ?? uri.Host, uri.AbsoluteUri));
            }
            return result;
        }
        catch (System.Text.Json.JsonException) { return []; }
        catch (InvalidOperationException) { return []; }
    }

    protected virtual ChatMessageMetadataModel? GetMessageMetadata(ChatTimelineMessage message)
    {
        if (message.Metadata != null)
        {
            return message.Metadata;
        }

        return TryGetChatMessage(message, out var dto)
            ? ChatMessageMetadata.FromExtraProperties(dto.ExtraProperties)
            : null;
    }

    protected static bool TryGetChatMessage(ChatTimelineMessage message, out ChatMessageDto dto)
    {
        if (message.Payload is ChatMessageDto chatMessage)
        {
            dto = chatMessage;
            return true;
        }

        dto = null!;
        return false;
    }

    protected virtual bool IsVoiceAttachment(ChatMessageMetadataModel? metadata)
    {
        return metadata?.ContentKind == ChatMessageContentKind.Voice
               || metadata?.Voice != null;
    }

    protected virtual async Task CopyAssistantMessageAsync(ChatTimelineMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Body))
        {
            return;
        }

        try
        {
            await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", message.Body);
            _copiedMessageId = message.Id;

            var copiedFeedbackCts = Interlocked.Exchange(ref _copiedFeedbackCts, new CancellationTokenSource());
            DisposeCancellationSource(copiedFeedbackCts);
            var token = _copiedFeedbackCts.Token;

            _ = ResetCopiedFeedbackAsync(message.Id, token);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Chat message could not be copied.");
            await Message.ErrorAsync(L["Messenger:CopyFailed"]);
        }
    }

    private async Task ResetCopiedFeedbackAsync(Guid messageId, CancellationToken token)
    {
        try
        {
            await Task.Delay(2000, token);
            if (_copiedMessageId == messageId)
            {
                _copiedMessageId = null;
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (TaskCanceledException)
        {
        }
    }

    private static string BuildProgressFingerprint(IReadOnlyList<ChatAssistantProgressStep> progressSteps)
    {
        if (progressSteps.Count == 0)
        {
            return string.Empty;
        }

        return string.Join('|', progressSteps.Select(step =>
            $"{step.Key}:{step.Status}:{step.Detail}"));
    }

    private async Task RetryUnavailableAiAsync()
    {
        if (MessengerState?.RetryAiResponseAsync != null)
        {
            await MessengerState.RetryAiResponseAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_subscribedMessengerState != null)
        {
            _subscribedMessengerState.StateChanged -= OnMessengerStateChanged;
            _subscribedMessengerState = null;
        }

        var copiedFeedbackCts = Interlocked.Exchange(ref _copiedFeedbackCts, null);
        DisposeCancellationSource(copiedFeedbackCts);

        if (_autoScrollInstalled)
        {
            try
            {
                await TimelineJs.DisposeAutoScrollAsync(_messagesElement);
            }
            catch
            {
                // Circuit may already be gone.
            }

            _autoScrollInstalled = false;
        }
    }
}
