using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareReplyCheck : ITransientDependency
{
    private readonly IEnumerable<ISystemOneDecisionClient> _clients;
    private readonly ISufiAIChatService _chat;
    private readonly HooshvareTextToolCallMarkupHandler _textToolCallMarkup;

    public HooshvareReplyCheck(
        IEnumerable<ISystemOneDecisionClient> clients,
        ISufiAIChatService chat,
        HooshvareTextToolCallMarkupHandler textToolCallMarkup)
    {
        _clients = clients;
        _chat = chat;
        _textToolCallMarkup = textToolCallMarkup;
    }

    public virtual async Task<SufiAIChatResponse> ApplyAsync(
        HooshvareOrchestrationResult orchestration,
        SufiAIChatResponse response,
        Guid? sessionId = null,
        CancellationToken cancellationToken = default)
    {
        if (AIToolLoopFinishReasons.IsLimit(response.FinishReason))
        {
            // sufi-chain#340: the canned limit message is not a claim to check or revise.
            return response;
        }

        response = await _textToolCallMarkup.ApplyAsync(
            orchestration,
            response,
            sessionId,
            cancellationToken);

        var passages = orchestration.Citations;
        if (passages.Count == 0 || _clients.FirstOrDefault() is not { } client || string.IsNullOrWhiteSpace(response.Content))
        {
            return response;
        }

        var questions = new Dictionary<string, SystemOneQuestion>();
        for (var index = 0; index < passages.Count && index < 8; index++)
        {
            questions["passage_" + index] = new SystemOneQuestion
            {
                Type = "noul",
                Instructions = "A claim in the reply is supported by passage " + passages[index].DocumentId + "."
            };
        }

        SystemOneDecisionResult? decision;
        try
        {
            decision = await client.TryDecideAsync(new SystemOneDecisionRequest
            {
                WorkspaceId = orchestration.WorkspaceBinding.WorkspaceId,
                State = new
                {
                    reply = response.Content,
                    passages = passages.Take(8).Select(passage => new { passage.DocumentId, passage.Title }).ToArray()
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
            // A failed Decisions call must not discard the reply that already arrived.
            return response;
        }

        if (decision == null || questions.Keys.Any(name => !decision.Answers.ContainsKey(name)))
        {
            return response;
        }

        var rejected = questions.Keys.Any(name => SystemOneDecisionResult.IsClearNo(decision.Answers[name]));
        var uncertain = questions.Keys.Any(name =>
            !SystemOneDecisionResult.IsClearYes(decision.Answers[name]) &&
            !SystemOneDecisionResult.IsClearNo(decision.Answers[name]));
        if (!rejected || uncertain)
        {
            return response;
        }

        var revision = await _chat.CompleteAsync(new SufiAIChatRequest
        {
            WorkspaceName = orchestration.Request.WorkspaceName,
            ModelConfigurationId = orchestration.Request.ModelConfigurationId,
            SystemPrompt = orchestration.Request.SystemPrompt,
            Temperature = orchestration.Request.Temperature,
            Messages = orchestration.Request.Messages
                .Append(new SufiAIChatMessage { Role = SufiAIChatRoles.Assistant, Content = response.Content })
                .Append(new SufiAIChatMessage
                {
                    Role = SufiAIChatRoles.User,
                    Content = "Revise the previous reply so every claim is supported by the retrieved passages."
                })
                .ToList()
        }, cancellationToken);
        return string.IsNullOrWhiteSpace(revision.Content) ? response : revision;
    }
}
