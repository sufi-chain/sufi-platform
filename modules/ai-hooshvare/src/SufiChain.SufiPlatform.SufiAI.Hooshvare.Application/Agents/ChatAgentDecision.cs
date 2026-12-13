using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// What the decisions model decided for one desk turn. Unsure or unavailable keeps the full tool catalog.
/// </summary>
public sealed class ChatAgentDecision
{
    public static ChatAgentDecision Full { get; } = new("full", fullCatalog: true, answerOnly: false, area: null, askLabels: []);

    private ChatAgentDecision(
        string mode,
        bool fullCatalog,
        bool answerOnly,
        string? area,
        IReadOnlyList<string> askLabels)
    {
        Mode = mode;
        FullCatalog = fullCatalog;
        AnswerOnly = answerOnly;
        Area = area;
        AskLabels = askLabels;
    }

    public string Mode { get; }

    public bool FullCatalog { get; }

    public bool AnswerOnly { get; }

    public string? Area { get; }

    public IReadOnlyList<string> AskLabels { get; }

    public static ChatAgentDecision From(SystemOneDecisionResult? decision, string? culture)
    {
        if (decision == null || !TryChoice(decision, "mode", out var mode))
        {
            return Full;
        }

        TryChoice(decision, "area", out var area);
        return mode switch
        {
            "answer" => new ChatAgentDecision("answer", fullCatalog: true, answerOnly: true, area: null, askLabels: []),
            "ask" => AskOrFull(area),
            "act" when area != null => new ChatAgentDecision("act", fullCatalog: false, answerOnly: false, area: area, askLabels: []),
            _ => Full
        };
    }

    private static ChatAgentDecision AskOrFull(string? area)
    {
        var labels = ChatAgentBehavior.DecisionAskLabels(area);
        return labels.Count >= 2
            ? new ChatAgentDecision("ask", fullCatalog: false, answerOnly: false, area: area, askLabels: labels)
            : Full;
    }

    private static bool TryChoice(SystemOneDecisionResult decision, string name, out string? choice)
    {
        choice = null;
        if (!decision.Answers.TryGetValue(name, out var answer) || !SystemOneDecisionResult.IsClearChoice(answer))
        {
            return false;
        }

        choice = answer.Choice?.Trim().ToLowerInvariant();
        if (name == "area" && choice is not ("support" or "calendar" or "routine" or "conversation"))
        {
            choice = null;
            return false;
        }

        return !string.IsNullOrWhiteSpace(choice);
    }
}

/// <summary>
/// One System One call before the chat model: act in one area, ask with a known menu, or answer with no tools.
/// </summary>
public class ChatAgentDecisionPreflight : ITransientDependency
{
    private readonly IEnumerable<ISystemOneDecisionClient> _clients;

    public ChatAgentDecisionPreflight(IEnumerable<ISystemOneDecisionClient> clients)
    {
        _clients = clients;
    }

    public virtual async Task<ChatAgentDecision> TryAsync(
        Guid workspaceId,
        string? userText,
        Guid? agentProfileId,
        Guid? projectId,
        string? culture,
        CancellationToken cancellationToken = default)
    {
        var client = _clients.FirstOrDefault();
        if (client == null || workspaceId == Guid.Empty)
        {
            return ChatAgentDecision.Full;
        }

        SystemOneDecisionResult? decision;
        try
        {
            decision = await client.TryDecideAsync(new SystemOneDecisionRequest
            {
                WorkspaceId = workspaceId,
                State = new
                {
                    message = userText,
                    agentProfileId = agentProfileId?.ToString("D"),
                    projectId = projectId?.ToString("D")
                },
                Questions = Questions()
            }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return ChatAgentDecision.Full;
        }

        return ChatAgentDecision.From(decision, culture);
    }

    private static Dictionary<string, SystemOneQuestion> Questions()
    {
        return new Dictionary<string, SystemOneQuestion>
        {
            ["mode"] = new SystemOneQuestion
            {
                Type = "choice",
                Instructions = "How should this desk turn proceed? Choose act when the request is complete, ask when the person must choose, or answer when no tool is needed.",
                Criteria = new Dictionary<string, string>
                {
                    ["act"] = "The request is complete enough to do the work with tools.",
                    ["ask"] = "Two or more real options fit and the person must choose.",
                    ["answer"] = "No tool is needed. Reply only."
                }
            },
            ["area"] = new SystemOneQuestion
            {
                Type = "choice",
                Instructions = "Which area should do the work?",
                Criteria = new Dictionary<string, string>
                {
                    ["support"] = "Tickets, a board summary, or stuck work.",
                    ["calendar"] = "A calendar event.",
                    ["routine"] = "A routine on this agent.",
                    ["conversation"] = "Only this conversation."
                }
            }
        };
    }
}
