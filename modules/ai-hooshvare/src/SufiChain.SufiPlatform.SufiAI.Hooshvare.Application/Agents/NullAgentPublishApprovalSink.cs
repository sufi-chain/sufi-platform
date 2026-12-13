using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class NullAgentPublishApprovalSink : IAgentPublishApprovalSink, ITransientDependency
{
    public Task<Guid?> RecordAsync(AgentPublishApprovalRequest request, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Guid?>(null);
    }
}
