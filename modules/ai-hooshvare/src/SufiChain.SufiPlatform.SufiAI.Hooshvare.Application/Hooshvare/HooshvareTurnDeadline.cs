using System;
using System.Threading;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Optional wall-clock cutoff for one assistant turn. The linked token is the same token the
/// provider call, its stream, and its retries observe.
/// Zero (the default) arms no deadline. A positive configured value is the only total cap.
/// </summary>
public static class HooshvareTurnDeadline
{
    public const int DefaultSeconds = 0;

    public static int Resolve(int configuredSeconds) =>
        configuredSeconds > 0 ? configuredSeconds : DefaultSeconds;

    public static CancellationTokenSource Link(CancellationToken caller, int seconds)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(caller);
        if (seconds > 0)
        {
            source.CancelAfter(TimeSpan.FromSeconds(seconds));
        }

        return source;
    }
}
