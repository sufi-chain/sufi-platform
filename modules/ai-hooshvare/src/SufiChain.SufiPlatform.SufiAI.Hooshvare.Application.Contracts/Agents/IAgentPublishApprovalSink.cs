namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentPublishApprovalRequest
{
    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? SessionId { get; set; }

    public Guid PageId { get; set; }

    public string? Culture { get; set; }

    public string ToolName { get; set; } = string.Empty;
}

public interface IAgentPublishApprovalSink
{
    Task<Guid?> RecordAsync(AgentPublishApprovalRequest request, CancellationToken cancellationToken = default);
}
