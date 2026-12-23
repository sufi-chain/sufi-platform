using System;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public static class ChatMessageExtraPropertyKeys
{
    public const string ContentKind = "message.contentKind";
    public const string Location = "message.location";
    public const string Voice = "message.voice";
    public const string QuestionCard = "message.questionCard";
    public const string ConnectorProvider = "connector.provider";
    public const string ConnectorMessageRef = "connector.messageRef";
    public const string ConnectorReplyToMessageRef = "connector.replyToMessageRef";
    public const string ConnectorConnectionId = "connector.connectionId";

    /// <summary>
    /// Marks a SignalR/client-only assistant notice that was never persisted.
    /// Used so a later real reply can replace a premature failure notice in the timeline.
    /// </summary>
    public const string EphemeralNotice = "message.ephemeralNotice";

    /// <summary>
    /// Operator composer retry token. The same id is one send, even when the hub echo never arrived.
    /// </summary>
    public const string ClientMessageId = "message.clientId";

    public static bool IsReserved(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        return key is ContentKind
            or Location
            or Voice
            or QuestionCard
            or ConnectorProvider
            or ConnectorMessageRef
            or ConnectorReplyToMessageRef
            or ConnectorConnectionId
            or EphemeralNotice
            or ClientMessageId
            || key.StartsWith("chat.assistantEffect.", StringComparison.Ordinal);
    }
}
