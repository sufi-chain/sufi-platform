namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;

/// <summary>
/// Runs assistant turns for different sessions at the same time, and turns for one session in order.
/// A lane exists only while it has work, so the map does not grow with the number of sessions.
/// </summary>
public sealed class ChatAssistantSessionLanes
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Queue<Func<Task>>> _lanes = new();

    /// <summary>Number of sessions that currently have queued or running work.</summary>
    public int ActiveLaneCount
    {
        get
        {
            lock (_gate)
            {
                return _lanes.Count;
            }
        }
    }

    public void Enqueue(Guid sessionId, Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        bool startDrainer;
        lock (_gate)
        {
            if (_lanes.TryGetValue(sessionId, out var pending))
            {
                pending.Enqueue(work);
                startDrainer = false;
            }
            else
            {
                var lane = new Queue<Func<Task>>();
                lane.Enqueue(work);
                _lanes[sessionId] = lane;
                startDrainer = true;
            }
        }

        if (startDrainer)
        {
            StartDrainer(sessionId);
        }
    }

    private void StartDrainer(Guid sessionId)
    {
        // The caller is an event handler with ambient tenant, principal and unit of work.
        // Detach so those AsyncLocal values do not leak into a long-running background drainer.
        using var flowSuppression = ExecutionContext.SuppressFlow();
        _ = Task.Run(() => DrainAsync(sessionId));
    }

    private async Task DrainAsync(Guid sessionId)
    {
        while (true)
        {
            Func<Task> work;
            lock (_gate)
            {
                if (!_lanes.TryGetValue(sessionId, out var pending) || pending.Count == 0)
                {
                    _lanes.Remove(sessionId);
                    return;
                }

                work = pending.Dequeue();
            }

            try
            {
                await work();
            }
            catch (Exception)
            {
                // The turn processor logs its own failure. Keep later turns in this session moving.
            }
        }
    }
}
