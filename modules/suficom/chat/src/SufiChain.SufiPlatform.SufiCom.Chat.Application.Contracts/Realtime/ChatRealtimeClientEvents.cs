namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

public static class ChatRealtimeClientEvents
{
    public const string MessageReceived = "MessageReceived";

    public const string SessionUpdated = "SessionUpdated";

    public const string UsageLimitExceeded = "UsageLimitExceeded";

    /// <summary>
    /// Ephemeral assistant-turn progress (RAG / MCP tool status) for the session group.
    /// </summary>
    public const string AssistantProgress = "AssistantProgress";

    /// <summary>
    /// Broadcast to the livechat-operators group whenever the waiting / active
    /// queue membership changes, so operator consoles can refresh their sidebar
    /// without polling.
    /// </summary>
    public const string OperatorQueueChanged = "OperatorQueueChanged";

    /// <summary>Ephemeral operator typing notice for the public session group.</summary>
    public const string TypingChanged = "TypingChanged";

    /// <summary>Ephemeral visitor typing notice for operator groups.</summary>
    public const string VisitorTypingChanged = "VisitorTypingChanged";
}
