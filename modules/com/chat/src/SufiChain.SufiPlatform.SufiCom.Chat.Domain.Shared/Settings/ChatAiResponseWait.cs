namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

/// <summary>
/// How long the messenger waits before it shows the "still working" unavailable hint.
/// 9.4 (sufi-chain#340): this does not end the turn and does not hide a later reply.
/// A reply that arrives after this window is still applied to the transcript.
/// </summary>
public static class ChatAiResponseWait
{
    public const int DefaultSeconds = 45;

    public const int MaxSeconds = 600;

    public static int ResolveSeconds(string? raw)
    {
        if (!int.TryParse(raw, out var seconds) || seconds <= 0)
        {
            return DefaultSeconds;
        }

        return seconds > MaxSeconds ? MaxSeconds : seconds;
    }

    public static TimeSpan Resolve(string? raw)
    {
        return TimeSpan.FromSeconds(ResolveSeconds(raw));
    }
}
