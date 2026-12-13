namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Public;

/// <summary>
/// Collapses overlapping visitor session starts into one task.
/// The first send and the automatic start used to both call start.
/// </summary>
public sealed class VisitorSessionStartGate
{
    private readonly object _gate = new();
    private Task? _inFlight;
    private int _starts;

    public int Starts => _starts;

    public Task RunAsync(Func<Task> start)
    {
        lock (_gate)
        {
            if (_inFlight is { IsCompleted: false })
            {
                return _inFlight;
            }

            _starts++;
            _inFlight = start();
            return _inFlight;
        }
    }
}
