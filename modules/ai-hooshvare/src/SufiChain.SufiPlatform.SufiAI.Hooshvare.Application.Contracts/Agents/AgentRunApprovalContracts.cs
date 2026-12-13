using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class DecideAgentRunInput
{
    public Guid RunId { get; set; }

    public bool Approved { get; set; }
}

public class AgentRunDecisionDto
{
    public Guid RunId { get; set; }

    public AgentRunStatus Status { get; set; }

    public bool ToolExecuted { get; set; }

    public string? Outcome { get; set; }
}

public interface IAgentRunApprovalAppService : IApplicationService
{
    Task<AgentRunDecisionDto> DecideAsync(DecideAgentRunInput input, CancellationToken cancellationToken = default);
}
