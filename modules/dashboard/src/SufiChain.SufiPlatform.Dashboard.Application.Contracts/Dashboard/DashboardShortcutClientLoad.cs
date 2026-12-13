namespace SufiChain.SufiPlatform.Dashboard.Dashboard;

/// <summary>
/// Client-side fail-soft loader for dashboard shortcuts. Caps wait time so a hung
/// menu/permission round-trip cannot leave the shortcuts tiles as skeletons forever.
/// </summary>
public static class DashboardShortcutClientLoad
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(12);

    public static async Task<List<DashboardShortcutDto>> LoadOrEmptyAsync(
        Func<CancellationToken, Task<List<DashboardShortcutDto>?>> load,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linked.CancelAfter(timeout ?? DefaultTimeout);

        try
        {
            return await load(linked.Token) ?? [];
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout (or other linked cancel that is not parent disposal/navigation).
            return [];
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return [];
        }
    }
}
