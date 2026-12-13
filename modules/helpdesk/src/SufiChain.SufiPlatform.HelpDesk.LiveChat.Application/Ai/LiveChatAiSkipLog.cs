using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;

/// <summary>
/// One Information line per session for a skip that used to be Debug.
/// </summary>
internal static class LiveChatAiSkipLog
{
    private static readonly ConcurrentDictionary<string, byte> Seen = new();

    public static void InformationOnce(
        ILogger logger,
        Guid sessionId,
        string key,
        string message,
        params object?[] args)
    {
        if (!Seen.TryAdd(sessionId.ToString("N") + ":" + key, 0))
        {
            return;
        }

        logger.LogInformation(message, args);
    }
}
