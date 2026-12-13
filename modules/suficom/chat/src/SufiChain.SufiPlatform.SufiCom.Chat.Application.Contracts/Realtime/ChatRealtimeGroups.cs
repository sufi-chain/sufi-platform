namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

public static class ChatRealtimeGroups
{
    public static string HooshvareTurn(Guid turnId, Guid userId, Guid? tenantId)
        => $"hooshvare-turn-{(tenantId.HasValue ? tenantId.Value.ToString("N") : "host")}-{userId:N}-{turnId:N}";

    public static string Session(Guid sessionId)
    {
        return $"chat-session-{sessionId:N}";
    }

    /// <summary>
    /// Operator-only twin of <see cref="Session"/>. Internal operator notes are pushed here only
    /// (sufi-chain#548); the visitor widget never joins it, so a note cannot reach a visitor circuit.
    /// </summary>
    public static string OperatorSession(Guid sessionId)
    {
        return $"chat-session-operators-{sessionId:N}";
    }

    public static string User(Guid userId)
    {
        return $"chat-user-{userId:N}";
    }

    /// <summary>
    /// Group every connected operator console joins to receive operator-wide
    /// queue change notifications (new waiting sessions, handoffs, closes, etc.).
    /// </summary>
    public static string Operators()
    {
        return "livechat-operators";
    }
}
