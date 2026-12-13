namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public readonly record struct WorkingMemoryMessage(string Role, string Content);

public sealed class WorkingMemoryBudgetResult
{
    public IReadOnlyList<WorkingMemoryMessage> Messages { get; init; } = Array.Empty<WorkingMemoryMessage>();

    public bool HardStop { get; init; }

    public int EstimatedTokens { get; init; }

    public int DroppedMessages { get; init; }

    public int TokenBudget { get; init; }
}

/// <summary>
/// Trims conversation history to the context token budget and reports the 95% hard stop.
/// Token estimates match <c>HooshvareContextTokenEstimator</c>: ceil(length / 4), plus 4 per message.
/// </summary>
public static class WorkingMemoryBudget
{
    public static WorkingMemoryBudgetResult Trim(
        IReadOnlyList<WorkingMemoryMessage> history,
        string? summary,
        string? incomingMessage,
        int maxContextTokens,
        int hardStopPercent)
    {
        var percent = hardStopPercent is > 0 and <= 100 ? hardStopPercent : 95;
        var window = maxContextTokens > 0 ? maxContextTokens : 200_000;
        var budget = Math.Max(1, window * percent / 100);
        var kept = history.ToList();
        var dropped = 0;
        while (kept.Count > 0 && Estimate(kept, summary, incomingMessage) > budget)
        {
            kept.RemoveAt(0);
            dropped++;
        }

        var estimated = Estimate(kept, summary, incomingMessage);
        return new WorkingMemoryBudgetResult
        {
            Messages = kept,
            HardStop = estimated > budget,
            EstimatedTokens = estimated,
            DroppedMessages = dropped,
            TokenBudget = budget
        };
    }

    public static int EstimateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return Math.Max(1, (int)Math.Ceiling(text.Length / 4m));
    }

    public static int Estimate(IReadOnlyList<WorkingMemoryMessage> messages, string? summary, string? incomingMessage)
    {
        var messageTokens = messages.Sum(message => EstimateText(message.Content) + 4);
        var incoming = string.IsNullOrWhiteSpace(incomingMessage) ? 0 : EstimateText(incomingMessage) + 4;
        return messageTokens + incoming + EstimateText(summary);
    }
}
