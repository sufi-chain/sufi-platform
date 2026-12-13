using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// A hooshvare belongs to the agent when its source module and kind match.
/// Prefix rules pick up a module family, such as every HelpDesk source module.
/// </summary>
public sealed class AgentHooshvareBindingRule
{
    public AgentHooshvareBindingRule(string sourceModule, HooshvareKind kind, bool matchPrefix = false)
    {
        SourceModule = sourceModule;
        Kind = kind;
        MatchPrefix = matchPrefix;
    }

    public string SourceModule { get; }

    public HooshvareKind Kind { get; }

    public bool MatchPrefix { get; }

    public bool Matches(string sourceModule, HooshvareKind kind)
    {
        if (Kind != kind || string.IsNullOrWhiteSpace(sourceModule))
        {
            return false;
        }

        if (MatchPrefix)
        {
            return sourceModule.StartsWith(SourceModule, StringComparison.Ordinal);
        }

        return string.Equals(sourceModule, SourceModule, StringComparison.Ordinal);
    }
}
