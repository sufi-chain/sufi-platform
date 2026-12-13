namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

/// <summary>
/// Which assistant the inbox should open. The query and the route are separate
/// because a Blazor route parameter hides a query of the same name.
/// </summary>
public static class ChatInboxAssistantUrl
{
    public static Guid? Resolve(
        Guid? queryAssistantId,
        Guid? routeAssistantId,
        string? assistant,
        string? agentKey,
        IEnumerable<ChatAssistantPickerOptionDto>? assistants)
    {
        if (queryAssistantId is Guid query && query != Guid.Empty)
        {
            return query;
        }

        if (routeAssistantId is Guid route && route != Guid.Empty)
        {
            return route;
        }

        if (Guid.TryParse(assistant, out var parsed) && parsed != Guid.Empty)
        {
            return parsed;
        }

        if (!string.IsNullOrWhiteSpace(agentKey) && assistants != null)
        {
            foreach (var item in assistants)
            {
                if (string.Equals(item.Key, agentKey, StringComparison.OrdinalIgnoreCase))
                {
                    return item.Id;
                }
            }
        }

        return null;
    }
}
