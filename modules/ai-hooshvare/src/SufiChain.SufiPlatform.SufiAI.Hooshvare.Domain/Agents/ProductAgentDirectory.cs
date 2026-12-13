using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// The agent directory. Cards, binding rules, and handoff edges are code.
/// Admin additions and hooshvares created later are matched when the catalog is queried.
/// </summary>
public static class ProductAgentDirectory
{
    public static IReadOnlyList<ProductAgentCard> Cards { get; } = BuildCards();

    public static AgentCatalogResult Query(AgentCatalogRequest request)
    {
        var agents = Cards.Where(card => CallerMayUseAgent(card, request)).ToList();
        if (!string.IsNullOrWhiteSpace(request.SkillOrTag))
        {
            agents = agents.Where(card =>
                    card.Skills.Contains(request.SkillOrTag, StringComparer.OrdinalIgnoreCase)
                    || card.Tags.Contains(request.SkillOrTag, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        var byAgent = new Dictionary<string, IReadOnlyList<AgentCatalogHooshvare>>(StringComparer.Ordinal);
        foreach (var agent in agents)
        {
            byAgent[agent.Key] = request.Hooshvares
                .Where(hooshvare => CallerMayUseHooshvare(hooshvare, request) && Owns(agent, hooshvare, request.Additions))
                .ToList();
        }

        return new AgentCatalogResult { Agents = agents, HooshvaresByAgent = byAgent };
    }

    public static IReadOnlyList<ProductAgentCard> Owners(
        AgentCatalogHooshvare hooshvare,
        IReadOnlyList<AgentHooshvareAddition>? additions = null)
    {
        additions ??= Array.Empty<AgentHooshvareAddition>();
        return Cards.Where(card => Owns(card, hooshvare, additions)).ToList();
    }

    public static AgentHandoffResult TryHandoff(
        string fromAgentKey,
        string toAgentKey,
        IReadOnlyList<string> path,
        int delegationsThisTurn,
        IReadOnlySet<string>? disabledAgentKeys = null,
        IReadOnlySet<string>? failedAgentKeys = null)
    {
        disabledAgentKeys ??= new HashSet<string>(StringComparer.Ordinal);
        failedAgentKeys ??= new HashSet<string>(StringComparer.Ordinal);

        if (delegationsThisTurn >= AgentHandoffLimits.MaxDelegationsPerTurn)
        {
            return AgentHandoffResult.Refuse("The delegation budget for this turn is used up.");
        }

        var nextDepth = path.Count;
        if (nextDepth > AgentHandoffLimits.MaxDepth)
        {
            return AgentHandoffResult.Refuse("Handoff depth is over 2.");
        }

        if (path.Contains(toAgentKey, StringComparer.Ordinal))
        {
            return AgentHandoffResult.Refuse("The handoff cycles back to an agent already on the path.");
        }

        if (disabledAgentKeys.Contains(toAgentKey))
        {
            return AgentHandoffResult.Refuse("The target agent is disabled.");
        }

        if (failedAgentKeys.Contains(toAgentKey))
        {
            return AgentHandoffResult.Refuse("The target agent failed.");
        }

        var source = Cards.FirstOrDefault(card => string.Equals(card.Key, fromAgentKey, StringComparison.Ordinal));
        var edge = source?.Handoffs.FirstOrDefault(item => string.Equals(item.TargetAgentKey, toAgentKey, StringComparison.Ordinal));
        if (edge == null)
        {
            return AgentHandoffResult.Refuse("No handoff edge is declared to that agent.");
        }

        var target = Cards.FirstOrDefault(card => string.Equals(card.Key, toAgentKey, StringComparison.Ordinal));
        if (target is not { IsEnabled: true })
        {
            return AgentHandoffResult.Refuse("The target agent is disabled.");
        }

        return AgentHandoffResult.Accept(edge.Reason);
    }

    private static bool Owns(
        ProductAgentCard agent,
        AgentCatalogHooshvare hooshvare,
        IReadOnlyList<AgentHooshvareAddition> additions)
    {
        if (PlatformHooshvareOwnership.Exclusions.ContainsKey(hooshvare.Key))
        {
            return false;
        }

        if (agent.ExplicitHooshvareKeys.Contains(hooshvare.Key, StringComparer.Ordinal))
        {
            return true;
        }

        if (additions.Any(addition =>
                string.Equals(addition.AgentKey, agent.Key, StringComparison.Ordinal)
                && string.Equals(addition.HooshvareKey, hooshvare.Key, StringComparison.Ordinal)))
        {
            return true;
        }

        return agent.Rules.Any(rule => rule.Matches(hooshvare.SourceModule, hooshvare.Kind));
    }

    private static bool CallerMayUseAgent(ProductAgentCard card, AgentCatalogRequest request)
    {
        if (!card.IsEnabled)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(card.RequiredFeatureName)
            && !request.EnabledFeatures.Contains(card.RequiredFeatureName))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(card.RequiredPermissionName)
            && !request.Permissions.Contains(card.RequiredPermissionName))
        {
            return false;
        }

        return true;
    }

    private static bool CallerMayUseHooshvare(AgentCatalogHooshvare hooshvare, AgentCatalogRequest request)
    {
        if (!hooshvare.IsEnabled)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(hooshvare.RequiredFeatureName)
            && !request.EnabledFeatures.Contains(hooshvare.RequiredFeatureName))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(hooshvare.RequiredPermissionName)
            && !request.Permissions.Contains(hooshvare.RequiredPermissionName))
        {
            return false;
        }

        return true;
    }

    private static List<ProductAgentCard> BuildCards()
    {
        var feature = SufiAiHooshvaresFeatures.Agents;
        return
        [
            Card(
                ProductAgentKeys.Cms,
                "CMS Agent",
                "Owns the CMS copilots.",
                ["cms", "content"],
                ["cms", "content"],
                feature,
                [new AgentHooshvareBindingRule("SufiCMS", HooshvareKind.Copilot)],
                [Edge(ProductAgentKeys.Chat, "Return the conversation to the coordinator.")]),
            Card(
                ProductAgentKeys.HelpDesk,
                "HelpDesk Agent",
                "Owns the HelpDesk hooshvares.",
                ["helpdesk", "support"],
                ["helpdesk", "support"],
                feature,
                [
                    new AgentHooshvareBindingRule("HelpDesk.", HooshvareKind.Copilot, matchPrefix: true),
                    new AgentHooshvareBindingRule("HelpDesk.", HooshvareKind.Assistant, matchPrefix: true)
                ],
                [
                    Edge(ProductAgentKeys.Finance, "Support found a billing question."),
                    Edge(ProductAgentKeys.Chat, "Return the conversation to the coordinator.")
                ]),
            Card(
                ProductAgentKeys.Growth,
                "Growth Agent",
                "Owns CRM, forms, and communication-template hooshvares.",
                ["growth", "crm"],
                ["growth", "crm"],
                feature,
                [
                    new AgentHooshvareBindingRule("SufiCRM.Contacts", HooshvareKind.Copilot),
                    new AgentHooshvareBindingRule("SufiForms", HooshvareKind.Copilot),
                    new AgentHooshvareBindingRule("SufiForms", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("SufiCom", HooshvareKind.Copilot)
                ],
                [Edge(ProductAgentKeys.Chat, "Return the conversation to the coordinator.")]),
            Card(
                ProductAgentKeys.Finance,
                "Finance Agent",
                "Owns the finance hooshvares.",
                ["finance", "payments"],
                ["finance", "payments"],
                feature,
                [new AgentHooshvareBindingRule("SufiFinance.", HooshvareKind.Assistant, matchPrefix: true)],
                [Edge(ProductAgentKeys.Ops, "Billing found a platform fault.")]),
            Card(
                ProductAgentKeys.Ops,
                "Ops Agent",
                "Owns the platform diagnostic hooshvares.",
                ["ops", "diagnostics"],
                ["ops", "diagnostics"],
                feature,
                [
                    new AgentHooshvareBindingRule("Tenants", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("Tags", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("ShortLinks", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("Menus", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("Localization", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("BackgroundJobs", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("Identity", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("AuditLogging", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("SufiAI", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("SufiSaas", HooshvareKind.Assistant)
                ],
                []),
            Card(
                ProductAgentKeys.Calendar,
                "Calendar Agent",
                "Owns the calendar hooshvare. Its write tools are on the host approval list.",
                ["calendar", "scheduling"],
                ["calendar", "scheduling"],
                feature,
                [new AgentHooshvareBindingRule("Calendar", HooshvareKind.Copilot)],
                [Edge(ProductAgentKeys.Chat, "Return the conversation to the coordinator.")]),
            Card(
                ProductAgentKeys.Chat,
                "Chat Agent",
                "Coordinates the other agents. This agent uses HooshvareKind.Agent.",
                ["chat", "coordination"],
                ["chat", "coordination"],
                feature,
                [
                    new AgentHooshvareBindingRule("SufiCom.Chat", HooshvareKind.Copilot),
                    new AgentHooshvareBindingRule("SufiCom.Chat", HooshvareKind.Assistant),
                    new AgentHooshvareBindingRule("SufiCom.Chat", HooshvareKind.Agent)
                ],
                [
                    Edge(ProductAgentKeys.Cms, "The visitor needs a site or page change."),
                    Edge(ProductAgentKeys.HelpDesk, "The visitor needs support on a ticket or a live chat."),
                    Edge(ProductAgentKeys.Growth, "The visitor is onboarding or working in CRM or forms."),
                    Edge(ProductAgentKeys.Finance, "The visitor needs a payment, invoice, or wallet answer."),
                    Edge(ProductAgentKeys.Ops, "The visitor needs a platform diagnostic."),
                    Edge(ProductAgentKeys.Calendar, "The visitor needs a calendar change.")
                ])
        ];
    }

    private static ProductAgentCard Card(
        string key,
        string name,
        string description,
        string[] skills,
        string[] tags,
        string feature,
        AgentHooshvareBindingRule[] rules,
        AgentHandoffEdge[] handoffs)
    {
        return new ProductAgentCard
        {
            Key = key,
            Name = name,
            Description = description,
            Skills = skills,
            Tags = tags,
            AccessLevel = AgentAccessLevel.Full,
            Version = "1.0",
            RequiredFeatureName = feature,
            Rules = rules,
            Handoffs = handoffs
        };
    }

    private static AgentHandoffEdge Edge(string target, string reason)
    {
        return new AgentHandoffEdge(target, reason);
    }
}

public sealed class AgentCatalogRequest
{
    public string? SkillOrTag { get; init; }

    public IReadOnlySet<string> EnabledFeatures { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlySet<string> Permissions { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlyList<AgentCatalogHooshvare> Hooshvares { get; init; } = Array.Empty<AgentCatalogHooshvare>();

    public IReadOnlyList<AgentHooshvareAddition> Additions { get; init; } = Array.Empty<AgentHooshvareAddition>();
}

public sealed class AgentCatalogResult
{
    public IReadOnlyList<ProductAgentCard> Agents { get; init; } = Array.Empty<ProductAgentCard>();

    public IReadOnlyDictionary<string, IReadOnlyList<AgentCatalogHooshvare>> HooshvaresByAgent { get; init; }
        = new Dictionary<string, IReadOnlyList<AgentCatalogHooshvare>>();
}
