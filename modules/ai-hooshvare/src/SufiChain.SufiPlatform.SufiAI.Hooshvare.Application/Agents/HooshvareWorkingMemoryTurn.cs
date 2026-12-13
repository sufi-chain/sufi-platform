using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Drops the oldest history until the turn fits the token budget. Kept messages stay as they were,
/// including content parts. A true hard stop means even the newest turn does not fit.
/// </summary>
public static class HooshvareWorkingMemoryTurn
{
    public static bool TryTrim(HooshvareRuntimeRequestDto input, int maxContextTokens, int hardStopPercent)
    {
        var budget = WorkingMemoryBudget.Trim(
            input.ConversationHistory.Select(message => new WorkingMemoryMessage(message.Role, message.Content)).ToList(),
            input.SessionSummary,
            input.Message,
            maxContextTokens,
            hardStopPercent);
        if (budget.HardStop)
        {
            return false;
        }

        if (budget.DroppedMessages > 0 && budget.DroppedMessages <= input.ConversationHistory.Count)
        {
            input.ConversationHistory = input.ConversationHistory.Skip(budget.DroppedMessages).ToList();
        }

        return true;
    }
}
