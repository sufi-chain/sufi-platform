using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Published when a durable agent run reaches <see cref="AgentRunStatus.Completed"/>.
/// </summary>
[Serializable]
[EventName("SufiAI.Hooshvare.AgentRunCompleted")]
public class AgentRunCompletedEto : SufiIntegrationEto
{
    public Guid RunId { get; set; }

    public Guid? UserId { get; set; }

    public string RoutedAgentKey { get; set; } = string.Empty;

    public string? Outcome { get; set; }

    public int PromptTokens { get; set; }

    public int CompletionTokens { get; set; }
}
