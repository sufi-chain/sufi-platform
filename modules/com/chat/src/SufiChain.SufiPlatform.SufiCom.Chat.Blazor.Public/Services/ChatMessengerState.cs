using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

public enum ChatMessengerMobileView
{
    ConversationList,
    Timeline
}

public sealed class ChatMessengerSignupRequiredState
{
    public string LocalizationKey { get; init; } = "Chat:AuthenticationRequired";
}

/// <summary>
/// One live assistant progress row shown while waiting for the AI reply.
/// </summary>
public sealed class ChatAssistantProgressStep
{
    public string Key { get; init; } = string.Empty;

    public string Stage { get; init; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ToolName { get; set; }

    public string? Detail { get; set; }

    public DateTime OccurredAt { get; set; }
}

public class ChatMessengerState
{
    private readonly ILogger _logger;
    public ChatMessengerState()
        : this(NullLogger<ChatMessengerState>.Instance)
    {
    }
    [ActivatorUtilitiesConstructor]
    public ChatMessengerState(ILogger<ChatMessengerState> logger)
    {
        _logger = logger;
    }
    public List<ChatSessionListDto> Sessions { get; set; } = new();

    public List<ChatMessageDto> Messages { get; set; } = new();

    public List<ChatAssistantProgressStep> AiProgressSteps { get; set; } = new();

    public Guid? SelectedSessionId { get; set; }

    public ChatSessionDto? SelectedSession { get; set; }

    public string DraftMessage { get; set; } = string.Empty;

    public List<Guid> DraftAttachmentFileIds { get; set; } = new();

    public ChatMessageMetadataModel? DraftMetadata { get; set; }

    public ChatComposerCapabilitiesDto? ComposerCapabilities { get; set; }

    public bool IsLoadingSessions { get; set; }

    public bool IsLoadingMessages { get; set; }

    public bool IsSendingMessage { get; set; }
    public bool IsWaitingForAiResponse { get; set; }
    public bool IsAiUnavailable { get; private set; }
    public Func<Task>? RetryAiResponseAsync { get; set; }
    /// <summary>
    /// User messages accepted while an assistant reply is still outstanding.
    /// The first reply must not clear <see cref="IsWaitingForAiResponse"/> until
    /// every accepted message has a reply.
    /// </summary>
    public int OutstandingAssistantTurns { get; private set; }
    public void BeginAssistantTurn()
    {
        OutstandingAssistantTurns++;
        ClearAiProgress();
        IsWaitingForAiResponse = true;
        IsAiUnavailable = false;
    }
    public void CancelAssistantTurn()
    {
        if (OutstandingAssistantTurns > 0)
        {
            OutstandingAssistantTurns--;
        }
        if (OutstandingAssistantTurns == 0)
        {
            ClearAiProgress();
            IsWaitingForAiResponse = false;
        }
        NotifyStateChanged();
    }
    public void CompleteAssistantTurn()
    {
        if (OutstandingAssistantTurns > 0)
        {
            OutstandingAssistantTurns--;
        }
        ClearAiProgress();
        IsWaitingForAiResponse = OutstandingAssistantTurns > 0;
    }

    public ChatMessengerMobileView MobileView { get; set; } = ChatMessengerMobileView.ConversationList;

    public ChatMessengerSignupRequiredState? SignupRequired { get; private set; }

    public event Action? StateChanged;

    public void NotifyStateChanged()
    {
        StateChanged?.Invoke();
    }
    private void NotifyTranscriptChanged()
    {
        unchecked
        {
            TranscriptVersion++;
        }
        NotifyStateChanged();
    }
    public int TranscriptVersion { get; private set; }
    public void AddMessageIfMissing(ChatMessageDto message)
    {
        if (Messages.Any(item => item.Id == message.Id))
        {
            return;
        }
        Messages.Add(message);
        NotifyTranscriptChanged();
    }
    public ChatMessageDto BeginLocalVisitorTurn(string body, Guid sessionId, Guid? senderUserId)
    {
        var local = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            Body = body,
            SenderKind = ChatMessageSenderKind.Visitor,
            SenderUserId = senderUserId,
            CreationTime = DateTime.UtcNow
        };
        Messages.Add(local);
        NotifyTranscriptChanged();
        return local;
    }
    public void ConfirmLocalVisitorTurn(ChatMessageDto local, ChatMessageDto sent)
    {
        if (local.Id == sent.Id)
        {
            return;
        }
        Messages.RemoveAll(item => item.Id == local.Id);
        if (Messages.All(item => item.Id != sent.Id))
        {
            Messages.Add(sent);
        }
        NotifyTranscriptChanged();
    }
    public void ClearMessages()
    {
        Messages.Clear();
        NotifyTranscriptChanged();
    }
    public void ReplaceMessages(IEnumerable<ChatMessageDto>? messages)
    {
        Messages.Clear();
        if (messages != null)
        {
            Messages.AddRange(messages);
        }
        NotifyTranscriptChanged();
    }

    /// <summary>
    /// Folds persisted rows into the live transcript. A local row stays until a server row
    /// shares its id or client message id. An empty server page does not clear locals.
    /// </summary>
    public void MergeServerMessages(IEnumerable<ChatMessageDto>? serverMessages)
    {
        var saved = (serverMessages ?? Enumerable.Empty<ChatMessageDto>())
            .OrderBy(message => message.CreationTime)
            .ToList();
        if (saved.Count == 0)
        {
            return;
        }

        foreach (var message in saved)
        {
            var index = Messages.FindIndex(item => SameTranscriptRow(item, message));
            if (index < 0)
            {
                Messages.Add(message);
            }
            else
            {
                Messages[index] = message;
            }
        }

        SortTranscript();
        NotifyTranscriptChanged();
    }

    private static bool SameTranscriptRow(ChatMessageDto local, ChatMessageDto server)
    {
        if (local.Id == server.Id)
        {
            return true;
        }

        if (ChatClientMessageId.IsRepeat(server.ExtraProperties, local.Id))
        {
            return true;
        }

        var localClient = ReadClientMessageId(local);
        var serverClient = ReadClientMessageId(server);
        return localClient.HasValue && localClient == serverClient;
    }

    private static Guid? ReadClientMessageId(ChatMessageDto message)
    {
        if (message.ExtraProperties == null
            || !message.ExtraProperties.TryGetValue(ChatMessageExtraPropertyKeys.ClientMessageId, out var stored)
            || stored == null)
        {
            return null;
        }

        return Guid.TryParse(stored.ToString(), out var clientId) && clientId != Guid.Empty
            ? clientId
            : null;
    }
    public bool ApplyIncomingMessage(ChatMessageDto message, Guid? expectedSessionId)
    {
        if (expectedSessionId.HasValue && message.SessionId != expectedSessionId.Value)
        {
            LogTranscript("rejected-session-mismatch", message, accepted: false);
            return false;
        }
        if (message.SenderKind == ChatMessageSenderKind.Assistant &&
            string.IsNullOrWhiteSpace(message.Body) &&
            message.QuestionCard == null &&
            message.AttachmentFileIds.Count == 0)
        {
            LogTranscript("ignored-empty-assistant", message, accepted: false);
            return false;
        }
        if (message.SenderKind == ChatMessageSenderKind.Assistant)
        {
            IsAiUnavailable = false;
            RemoveEphemeralAssistantNotices(message.SessionId);
            var isNew = Messages.All(item => item.Id != message.Id);
            if (isNew && (IsWaitingForAiResponse || OutstandingAssistantTurns > 0))
            {
                CompleteAssistantTurn();
            }
        }
        if (Messages.All(item => item.Id != message.Id))
        {
            Messages.Add(message);
            SortTranscript();
        }
        LogTranscript("applied", message, accepted: true);
        NotifyTranscriptChanged();
        return true;
    }
    private void SortTranscript() => Messages.Sort(ChatTranscriptOrder.Compare);

    private void LogTranscript(string outcome, ChatMessageDto message, bool accepted)
    {
        var last = Messages.LastOrDefault();
        _logger.LogInformation(
            "Chat transcript {Outcome}. Accepted={Accepted} SessionId={SessionId} SelectedSessionId={SelectedSessionId} Count={Count} Waiting={Waiting} MessageId={MessageId} SenderKind={SenderKind} BodyLength={BodyLength} LastId={LastId} LastKind={LastKind} LastBodyLength={LastBodyLength}",
            outcome,
            accepted,
            message.SessionId,
            SelectedSessionId,
            Messages.Count,
            IsWaitingForAiResponse,
            message.Id,
            message.SenderKind,
            message.Body?.Length ?? 0,
            last?.Id,
            last?.SenderKind,
            last?.Body?.Length ?? 0);
    }
    public void SelectSession(Guid sessionId)
    {
        SelectedSessionId = sessionId;
        OutstandingAssistantTurns = 0;
        IsWaitingForAiResponse = false;
        MobileView = ChatMessengerMobileView.Timeline;
        NotifyStateChanged();
    }

    public void ShowConversationList()
    {
        MobileView = ChatMessengerMobileView.ConversationList;
        NotifyStateChanged();
    }

    public void ClearSignupRequired()
    {
        SignupRequired = null;
        NotifyStateChanged();
    }

    public void ClearDraft()
    {
        DraftMessage = string.Empty;
        DraftAttachmentFileIds.Clear();
        DraftMetadata = null;
        NotifyStateChanged();
    }

    public void ApplyUsageLimit(ChatUsageCheckResultDto result)
    {
        if (result.Action == LimitExceededAction.RequireAuthentication || result.RequiresAuthentication)
        {
            SignupRequired = new ChatMessengerSignupRequiredState
            {
                LocalizationKey = result.LocalizationKey ?? "Chat:AuthenticationRequired"
            };
        }

        NotifyStateChanged();
    }

    /// <summary>
    /// Appends an ephemeral assistant notice to the timeline and clears the AI waiting state.
    /// Used when a direct hooshvare request fails so the timeline does not appear stuck.
    /// </summary>
    public void FailAiResponse(string localizedNotice, Guid? sessionId = null)
    {
        var notice = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId ?? SelectedSessionId ?? Guid.Empty,
            Body = localizedNotice,
            SenderKind = ChatMessageSenderKind.Assistant,
            CreationTime = DateTime.UtcNow
        };
        notice.ExtraProperties[ChatMessageExtraPropertyKeys.EphemeralNotice] = true;
        Messages.Add(notice);

        ClearAiProgress();
        if (OutstandingAssistantTurns > 0)
        {
            CompleteAssistantTurn();
        }
        else
        {
            IsWaitingForAiResponse = false;
        }
        NotifyTranscriptChanged();
    }

    public void CompleteAiResponseWait()
    {
        OutstandingAssistantTurns = 0;
        ClearAiProgress();
        IsWaitingForAiResponse = false;
        NotifyStateChanged();
    }
    public void MarkAiUnavailable()
    {
        OutstandingAssistantTurns = 0;
        ClearAiProgress();
        IsWaitingForAiResponse = false;
        IsAiUnavailable = true;
        NotifyStateChanged();
    }

    /// <summary>
    /// A missed reply or a response-wait timeout must not leave Send disabled.
    /// The turn itself is not cancelled: a later reply can still be applied.
    /// </summary>
    public void ReleaseAfterMissedReply()
    {
        MarkAiUnavailable();
        IsSendingMessage = false;
        NotifyStateChanged();
    }

    public Guid? ProgressTurnId { get; private set; }
    public void BeginProgressTurn(Guid turnId)
    {
        ClearAiProgress();
        ProgressTurnId = turnId;
    }
    public void EndProgressTurn() => ProgressTurnId = null;
    public void ClearAiProgress()
    {
        ProgressTurnId = null;
        AiProgressSteps.Clear();
    }

    /// <summary>
    /// Merges a SignalR progress event into the live thinking indicator list.
    /// Tool call/result rows are keyed by tool name so status updates in place.
    /// </summary>
    public void ApplyAssistantProgress(ChatAssistantProgressDto progress)
    {
        if (progress.TurnId.HasValue
            ? ProgressTurnId != progress.TurnId
            : ProgressTurnId.HasValue || SelectedSessionId != progress.SessionId)
        {
            return;
        }

        var key = BuildProgressKey(progress);
        var existing = AiProgressSteps.FirstOrDefault(step => step.Key == key);
        if (existing != null)
        {
            existing.Status = progress.Status;
            existing.Detail = progress.Detail;
            existing.OccurredAt = progress.OccurredAt;
        }
        else
        {
            AiProgressSteps.Add(new ChatAssistantProgressStep
            {
                Key = key,
                Stage = progress.Stage,
                Status = progress.Status,
                ToolName = progress.ToolName,
                Detail = progress.Detail,
                OccurredAt = progress.OccurredAt
            });
        }

        // Promote tool_result into the matching calling_tool row when present.
        if (string.Equals(progress.Stage, "tool_result", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(progress.ToolName))
        {
            var callingKey = "calling_tool:" + progress.ToolName;
            var calling = AiProgressSteps.FirstOrDefault(step => step.Key == callingKey);
            if (calling != null)
            {
                calling.Status = progress.Status;
                calling.Detail = progress.Detail;
                calling.OccurredAt = progress.OccurredAt;
                AiProgressSteps.RemoveAll(step => step.Key == key && step.Stage == "tool_result");
            }
        }

        NotifyStateChanged();
    }

    private static string BuildProgressKey(ChatAssistantProgressDto progress)
    {
        if (!string.IsNullOrWhiteSpace(progress.ToolName) &&
            (string.Equals(progress.Stage, "calling_tool", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(progress.Stage, "tool_result", StringComparison.OrdinalIgnoreCase)))
        {
            return progress.Stage + ":" + progress.ToolName;
        }

        return progress.Stage;
    }

    /// <summary>
    /// Removes client/SignalR-only assistant failure notices for a session so a later real reply
    /// does not leave a stale "couldn't generate a reply" bubble above the answer.
    /// </summary>
    public void RemoveEphemeralAssistantNotices(Guid sessionId)
    {
        Messages.RemoveAll(message =>
            message.SessionId == sessionId &&
            message.SenderKind == ChatMessageSenderKind.Assistant &&
            IsEphemeralAssistantNotice(message));
    }

    public static bool IsEphemeralAssistantNotice(ChatMessageDto message)
    {
        if (!message.ExtraProperties.TryGetValue(ChatMessageExtraPropertyKeys.EphemeralNotice, out var value) ||
            value is null)
        {
            return false;
        }

        return value switch
        {
            bool flag => flag,
            string text => bool.TryParse(text, out var parsed) && parsed,
            _ => false
        };
    }

    /// <summary>
    /// Returns the messenger state to its initial shape. Required because this state is
    /// scoped to the Blazor Server circuit, so it survives navigation between pages that
    /// share it (e.g. the Calendar hooshvare page and the chat inbox). Each host page must
    /// call this at the start of initialization to avoid rendering the previous page's
    /// selected session, messages, and drafts.
    /// </summary>
    public void Reset()
    {
        Sessions.Clear();
        Messages.Clear();
        AiProgressSteps.Clear();
        SelectedSessionId = null;
        ProgressTurnId = null;
        SelectedSession = null;
        DraftMessage = string.Empty;
        DraftAttachmentFileIds.Clear();
        DraftMetadata = null;
        ComposerCapabilities = null;
        IsLoadingSessions = false;
        IsLoadingMessages = false;
        IsSendingMessage = false;
        OutstandingAssistantTurns = 0;
        IsWaitingForAiResponse = false;
        IsAiUnavailable = false;
        MobileView = ChatMessengerMobileView.ConversationList;
        SignupRequired = null;
        TranscriptVersion = 0;
        NotifyStateChanged();
    }
}
