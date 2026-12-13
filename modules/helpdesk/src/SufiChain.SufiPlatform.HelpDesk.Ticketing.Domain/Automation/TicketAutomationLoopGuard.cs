namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

/// <summary>
/// Stops a rule from running again on the same ticket inside one cause-and-effect chain,
/// and stops the chain once it is deeper than <see cref="MaxDepth"/>.
/// </summary>
public static class TicketAutomationLoopGuard
{
    public const int MaxDepth = 5;

    private static readonly AsyncLocal<TicketAutomationChain?> Ambient = new();

    public static TicketAutomationLease TryEnter(Guid ruleId, Guid ticketId)
    {
        var previous = Ambient.Value;
        var depth = (previous?.Depth ?? 0) + 1;
        if (depth > MaxDepth)
        {
            return TicketAutomationLease.Blocked(previous, "depth");
        }

        if (previous != null && previous.Seen.Contains((ruleId, ticketId)))
        {
            return TicketAutomationLease.Blocked(previous, "repeat");
        }

        var next = previous == null
            ? TicketAutomationChain.Start(ruleId, ticketId)
            : previous.Next(ruleId, ticketId);
        Ambient.Value = next;
        return TicketAutomationLease.Entered(previous, next);
    }

    public static void Exit(TicketAutomationChain? previous) => Ambient.Value = previous;

    public static void Reset() => Ambient.Value = null;
}

public sealed class TicketAutomationChain
{
    public Guid ChainId { get; }
    public int Depth { get; }
    public HashSet<(Guid RuleId, Guid TicketId)> Seen { get; }

    private TicketAutomationChain(Guid chainId, int depth, HashSet<(Guid RuleId, Guid TicketId)> seen)
    {
        ChainId = chainId;
        Depth = depth;
        Seen = seen;
    }

    public static TicketAutomationChain Start(Guid ruleId, Guid ticketId)
    {
        return new TicketAutomationChain(Guid.NewGuid(), 1, new HashSet<(Guid, Guid)> { (ruleId, ticketId) });
    }

    public TicketAutomationChain Next(Guid ruleId, Guid ticketId)
    {
        var seen = new HashSet<(Guid, Guid)>(Seen) { (ruleId, ticketId) };
        return new TicketAutomationChain(ChainId, Depth + 1, seen);
    }
}

public readonly struct TicketAutomationLease
{
    public bool Allowed { get; init; }
    public TicketAutomationChain? Previous { get; init; }
    public TicketAutomationChain? Chain { get; init; }
    public string? Reason { get; init; }
    public int Depth => Chain?.Depth ?? 0;
    public Guid ChainId => Chain?.ChainId ?? Guid.Empty;

    public static TicketAutomationLease Entered(TicketAutomationChain? previous, TicketAutomationChain chain) =>
        new() { Allowed = true, Previous = previous, Chain = chain };

    public static TicketAutomationLease Blocked(TicketAutomationChain? previous, string reason) =>
        new() { Allowed = false, Previous = previous, Chain = previous, Reason = reason };
}
