namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// One stored assistant reply per user message. A retried event has a new event id and the same message id.
/// </summary>
public static class ChatAssistantReplyIdentity
{
    public static Guid OperationId(Guid userMessageId, Guid eventId)
    {
        return userMessageId != Guid.Empty ? userMessageId : eventId;
    }
}
