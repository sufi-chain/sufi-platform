namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public static class ChatSessionExtraPropertyKeys
{
    public const string AssistantWorkspaceId = "assistant.workspaceId";
    public const string AssistantWorkspaceName = "assistant.workspaceName";
    public const string AssistantId = "assistant.assistantId";
    public const string OrchestrationMode = "assistant.orchestrationMode";
    public const string SessionOrigin = "session.origin";
    public const string ConnectorProvider = "connector.provider";
    public const string ConnectorThreadRef = "connector.threadRef";
    public const string ConnectorLastMessageRef = "connector.lastMessageRef";
    public const string ConnectorReplyToMessageRef = "connector.replyToMessageRef";
    public const string ConnectorParticipantAddress = "connector.participantAddress";
    public const string ConnectorParticipantName = "connector.participantName";
    public const string ConnectorConnectionId = "connector.connectionId";

    public static bool IsReserved(string? key)
    {
        return key is AssistantWorkspaceId
            or AssistantWorkspaceName
            or AssistantId
            or OrchestrationMode
            or SessionOrigin
            or ConnectorProvider
            or ConnectorThreadRef
            or ConnectorLastMessageRef
            or ConnectorReplyToMessageRef
            or ConnectorParticipantAddress
            or ConnectorParticipantName
            or ConnectorConnectionId;
    }
}
