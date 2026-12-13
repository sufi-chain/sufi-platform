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

        var minutes = waitingSeconds.Value / 60;
        return minutes < 1 ? $"{waitingSeconds.Value}s" : $"{minutes}m";
    }
}
