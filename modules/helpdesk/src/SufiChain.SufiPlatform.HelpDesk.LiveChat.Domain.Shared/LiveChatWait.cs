namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

/// <summary>
/// Waiting time in seconds. Unspecified timestamps are UTC, matching stored queued times.
/// A local value is converted first so a kind mix-up cannot inflate the wait.
/// </summary>
public static class LiveChatWait
{
    public static int ElapsedSeconds(DateTime queuedAt, DateTime now)
    {
        var seconds = (int)Math.Floor((ToUtc(now) - ToUtc(queuedAt)).TotalSeconds);
        return seconds < 0 ? 0 : seconds;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
