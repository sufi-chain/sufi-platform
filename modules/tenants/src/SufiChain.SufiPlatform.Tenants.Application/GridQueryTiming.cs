namespace SufiChain.SufiPlatform.Tenants;

/// <summary>
/// Grids log when one list call exceeds a second. Shorter calls stay quiet.
/// </summary>
public static class GridQueryTiming
{
    public const int SlowMilliseconds = 1000;

    public static bool IsSlow(long elapsedMilliseconds) => elapsedMilliseconds >= SlowMilliseconds;
}
