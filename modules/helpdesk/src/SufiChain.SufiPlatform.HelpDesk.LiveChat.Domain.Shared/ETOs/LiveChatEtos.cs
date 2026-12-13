using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

[Serializable]
[EventName("SufiHelpDesk.LiveChat.SessionStarted")]
public class LiveChatSessionStartedEto : SufiIntegrationEto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid InboxId { get; set; }
    public Guid ProjectId { get; set; }
    public string? VisitorDisplayName { get; set; }
    public bool IsAnonymous { get; set; }
}

[Serializable]
[EventName("SufiHelpDesk.LiveChat.HandoffChanged")]
public class LiveChatHandoffChangedEto : SufiIntegrationEto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid InboxId { get; set; }
    public HandoffMode PreviousMode { get; set; }
    public HandoffMode CurrentMode { get; set; }
    public LiveChatHandoffReason Reason { get; set; }
    public Guid? OperatorUserId { get; set; }
    public DateTime ChangedAt { get; set; }
}

[Serializable]
[EventName("SufiHelpDesk.LiveChat.OperatorAssigned")]
public class LiveChatOperatorAssignedEto : SufiIntegrationEto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid OperatorUserId { get; set; }
    public LiveChatHandoffReason Reason { get; set; }
    public DateTime AssignedAt { get; set; }
}

[Serializable]
[EventName("SufiHelpDesk.LiveChat.AiReply")]
public class LiveChatAiReplyEto : SufiIntegrationEto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public Guid ChatMessageId { get; set; }
    public Guid WorkspaceId { get; set; }
    public DateTime RepliedAt { get; set; }
}

[Serializable]
[EventName("SufiHelpDesk.LiveChat.AiDenied")]
public class LiveChatAiDeniedEto : SufiIntegrationEto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime DeniedAt { get; set; }
}

[Serializable]
[EventName("SufiHelpDesk.LiveChat.SessionClosed")]
public class LiveChatSessionClosedEto : SufiIntegrationEto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public DateTime ClosedAt { get; set; }
}
