using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public interface IChatAgentOrchestratorAppService : IApplicationService
{
    Task<ChatAgentTurnResultDto> HandleUserMessageAsync(
        ChatAgentUserTurnInput input,
        CancellationToken cancellationToken = default);

    Task<ChatAgentTurnResultDto> ContinueAsync(ChatAgentContinueInput input);
}

public class ChatAgentUserTurnInput
{
    public Guid SessionId { get; set; }

    public Guid UserMessageId { get; set; }

    public string Text { get; set; } = string.Empty;

    public string? PageId { get; set; }

    public string? Culture { get; set; }

    public Guid? AgentProfileId { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    /// <summary>Live tool-progress group for this send. The desk joins it before the turn.</summary>
    public Guid? ProgressTurnId { get; set; }
}

public class ChatAgentContinueInput
{
    public Guid MessageId { get; set; }

    public bool Accepted { get; set; }

    public bool Declined { get; set; }

    public string? AnswerText { get; set; }

    public string? Culture { get; set; }
}

public class ChatAgentTurnResultDto
{
    public bool QuestionPosted { get; set; }

    public string? AssistantBody { get; set; }

    public string? ProductAgentKey { get; set; }

    public string? HooshvareKey { get; set; }

    public string? DraftOrPageId { get; set; }

    public string? MissReason { get; set; }

    public bool RuntimeInvoked { get; set; }

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }

    public int? TotalTokens { get; set; }

    public string? ProviderName { get; set; }

    public string? WorkspaceName { get; set; }
}
