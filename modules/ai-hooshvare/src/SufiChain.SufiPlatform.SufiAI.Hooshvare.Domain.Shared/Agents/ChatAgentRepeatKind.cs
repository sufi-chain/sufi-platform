namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// How often a desk routine runs after its required clock time.
/// </summary>
public enum ChatAgentRepeatKind
{
    None = 0,
    Minutes = 1,
    Hours = 2,
    Daily = 3,
    Weekly = 4,
    Monthly = 5,
    Yearly = 6
}

public static class ChatAgentRepeatRules
{
    public const int MinimumMinutes = 15;

    public const int MinimumHours = 1;
}
