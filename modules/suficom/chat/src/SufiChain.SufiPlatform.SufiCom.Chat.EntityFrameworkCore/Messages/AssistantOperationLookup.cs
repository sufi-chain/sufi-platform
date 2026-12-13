namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Lookup for one assistant turn. The extra null check matches the filtered index
/// on (AssistantOperationId, AssistantPartIndex) WHERE AssistantOperationId IS NOT NULL.
/// The part cap and command timeout keep a lock wait from using the 30 second default.
/// </summary>
public static class AssistantOperationLookup
{
    public const int CommandTimeoutSeconds = 5;

    public const int MaxParts = 64;

    public static IQueryable<ChatMessage> Apply(IQueryable<ChatMessage> messages, Guid operationId) =>
        messages
            .Where(x => x.AssistantOperationId != null && x.AssistantOperationId == operationId)
            .OrderBy(x => x.AssistantPartIndex)
            .ThenBy(x => x.Id)
            .Take(MaxParts);
}
