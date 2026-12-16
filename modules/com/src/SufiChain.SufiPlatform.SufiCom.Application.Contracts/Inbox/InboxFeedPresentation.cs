namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Decides when the inbox feed shows a skeleton, the empty state, or the list.
/// The empty state is only valid after a completed load returned no rows.
/// </summary>
public static class InboxFeedPresentation
{
    public static bool ShowSkeleton(bool initialLoadCompleted, bool isLoading, int itemCount)
    {
        if (!initialLoadCompleted)
        {
            return true;
        }

        return isLoading && itemCount == 0;
    }

    public static bool ShowEmpty(bool initialLoadCompleted, bool isLoading, int itemCount)
    {
        return initialLoadCompleted && !isLoading && itemCount == 0;
    }

    public static bool ShowError(bool initialLoadCompleted, bool loadFailed, int itemCount)
    {
        return initialLoadCompleted && loadFailed && itemCount == 0;
    }

    public static int CapPageSize(int requested, int max = 50)
    {
        if (requested < 1)
        {
            return 1;
        }

        return requested > max ? max : requested;
    }
}

/// <summary>
/// Unread filter and the confirm gate for mark-all. The count is the unread rows
/// in the same list the inbox shows, and a declined confirm leaves that list alone.
/// </summary>
public static class InboxUnreadFilter
{
    public static IReadOnlyList<T> Apply<T>(IEnumerable<T> items, bool onlyUnread, Func<T, bool> isRead)
    {
        var list = items as IReadOnlyList<T> ?? items.ToList();
        if (!onlyUnread)
        {
            return list.ToList();
        }

        return list.Where(item => !isRead(item)).ToList();
    }

    public static long Count<T>(IEnumerable<T> items, Func<T, bool> isRead) =>
        items.LongCount(item => !isRead(item));

    public static string Label(string unreadCaption, long unreadCount) =>
        $"{unreadCaption} ({unreadCount})";

    public static bool ShouldMarkAll(bool confirmed) => confirmed;
}
