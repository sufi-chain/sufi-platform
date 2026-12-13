using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public sealed class HooshvareDecisionPreflightResult
{
    public Guid? ChatRouteId { get; init; }

    public bool? SearchKb { get; init; }

    public bool? WebRequired { get; init; }
}

public class HooshvareDecisionPreflight : ITransientDependency
{
    private readonly IEnumerable<ISystemOneDecisionClient> _clients;

    public HooshvareDecisionPreflight(IEnumerable<ISystemOneDecisionClient> clients)
    {
        _clients = clients;
    }

    public virtual async Task<HooshvareDecisionPreflightResult> TryAsync(
        Guid workspaceId,
        HooshvareDefinition definition,
        HooshvareRuntimeRequestDto input,
        HooshvareRuntimeOptions options,
        IReadOnlyList<Guid> allowedRouteIds,
        CancellationToken cancellationToken = default)
    {
        var client = _clients.FirstOrDefault();
        if (client == null)
        {
            return new HooshvareDecisionPreflightResult();
        }

        var questions = new Dictionary<string, SystemOneQuestion>();
        var pickRoute = !input.ModelConfigurationId.HasValue &&
                        definition.AllowUserModelSelection &&
                        allowedRouteIds.Count > 1;
        if (pickRoute)
        {
            questions["route"] = new SystemOneQuestion
            {
                Type = "choice",
                Instructions = "Which chat route should answer this turn?",
                Criteria = allowedRouteIds.ToDictionary(id => id.ToString("D"), id => id.ToString("D"))
            };
        }

        if (options.UseRag)
        {
            questions["search_kb"] = new SystemOneQuestion
            {
                Type = "noul",
                Instructions = "This turn needs a knowledge-base search for documented facts that are not already in the conversation."
            };
        }

        if (options.UseWebSearch)
        {
            questions["web"] = new SystemOneQuestion
            {
                Type = "noul",
                Instructions = "This turn needs a live web search for current external information."
            };
        }

        if (questions.Count == 0)
        {
            return new HooshvareDecisionPreflightResult();
        }

        SystemOneDecisionResult? decision;
        try
        {
            decision = await client.TryDecideAsync(new SystemOneDecisionRequest
            {
                WorkspaceId = workspaceId,
                State = new
                {
                    message = input.Message,
                    systemPrompt = definition.SystemPrompt
                },
                Questions = questions
            }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // The Decisions model is optional. A failed call keeps the configured route and tools.
            return new HooshvareDecisionPreflightResult();
        }

        if (decision == null)
        {
            return new HooshvareDecisionPreflightResult();
        }

        Guid? routeId = null;
        if (pickRoute &&
            decision.Answers.TryGetValue("route", out var route) &&
            SystemOneDecisionResult.IsClearChoice(route) &&
            Guid.TryParse(route.Choice, out var parsed) &&
            allowedRouteIds.Contains(parsed))
        {
            routeId = parsed;
        }

        return new HooshvareDecisionPreflightResult
        {
            ChatRouteId = routeId,
            SearchKb = ReadNoul(decision, "search_kb"),
            WebRequired = ReadNoul(decision, "web")
        };
    }

    private static bool? ReadNoul(SystemOneDecisionResult decision, string name)
    {
        if (!decision.Answers.TryGetValue(name, out var answer))
        {
            return null;
        }

        if (SystemOneDecisionResult.IsClearYes(answer))
        {
            return true;
        }

        if (SystemOneDecisionResult.IsClearNo(answer))
        {
            return false;
        }

        return null;
    }
}
