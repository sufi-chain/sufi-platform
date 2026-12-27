namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Typing;

/// <summary>
/// Shared throttle for visitor/operator drafting notices (one send per interval while typing).
/// </summary>
public static class LiveChatTypingThrottle
{
    public static bool ShouldSend(
        bool typing,
        bool previouslySent,
        DateTime utcNow,
        DateTime lastSentUtc,
        TimeSpan minInterval)
    {
        if (typing && previouslySent && utcNow - lastSentUtc < minInterval)
        {
            return false;
        }

        if (!typing && !previouslySent)
        {
            return false;
        }

        return true;
    }
}
