using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentTurnToolCallLog : IScopedDependency
{
    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlySet<string> Names => _names;

    public void Add(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            _names.Add(name);
        }
    }
}
