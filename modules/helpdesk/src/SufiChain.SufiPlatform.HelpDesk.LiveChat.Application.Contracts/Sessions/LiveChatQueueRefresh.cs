using SufiChain.SufiPlatform.HelpDesk.LiveChat;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

/// <summary>
/// Quiet console refresh must notice a longer wait, not only a new queue id.
/// </summary>
public static class LiveChatQueueRefresh
{
    public static bool WaitChanged(
        IReadOnlyList<LiveChatQueueListDto> current,
        IReadOnlyList<LiveChatQueueListDto> next)
    {
        if (current.Count != next.Count)
        {
            return true;
        }

        var byId = current.ToDictionary(item => item.Id);
        foreach (var item in next)
        {
            if (!byId.TryGetValue(item.Id, out var existing))
            {
                return true;
            }

            if (existing.WaitingSeconds != item.WaitingSeconds ||
                existing.IsAwaitingWarning != item.IsAwaitingWarning)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsWarning(int? waitingSeconds, int warnMinutes = LiveChatConsts.DefaultQueueWaitWarnMinutes) =>
        warnMinutes > 0 && waitingSeconds.GetValueOrDefault() >= warnMinutes * 60;

    /// <summary>Zero minutes leaves the waiting session open. A past stamp at or before the cutoff is abandoned.</summary>
    public static bool IsAbandoned(DateTime? lastActivityUtc, DateTime nowUtc, int idleMinutes) =>
        idleMinutes > 0
        && lastActivityUtc.HasValue
        && lastActivityUtc.Value <= nowUtc.AddMinutes(-idleMinutes);

    public static string ItemClass(bool selected, bool warning)
    {
        var css = selected
            ? "livechat-queue-item livechat-queue-item--selected"
            : "livechat-queue-item";
        return warning ? css + " livechat-queue-item--warning" : css;
    }

    public static string FormatWait(int? waitingSeconds)
    {
        if (!waitingSeconds.HasValue || waitingSeconds.Value <= 0)
        {
            return "-";
        }

        var total = waitingSeconds.Value;
        if (total < 60)
        {
            return $"{total}s";
        }

        var days = total / 86_400;
        var hours = (total % 86_400) / 3_600;
        var minutes = (total % 3_600) / 60;
        if (days > 0)
        {
            if (hours > 0)
            {
                return $"{days}d {hours}h";
            }

            return minutes > 0 ? $"{days}d {minutes}m" : $"{days}d";
        }

        if (hours > 0)
        {
            return minutes > 0 ? $"{hours}h {minutes}m" : $"{hours}h";
        }

        return $"{minutes}m";
    }
}
