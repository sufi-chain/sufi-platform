using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentRunArtifact : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid RunId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    public virtual string Content { get; protected set; } = string.Empty;

    protected AgentRunArtifact()
    {
    }

    public AgentRunArtifact(Guid id, Guid? tenantId, Guid runId, string name, string content)
        : base(id)
    {
        TenantId = tenantId;
        RunId = runId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), AgentFoundationsConsts.MaxArtifactNameLength);
        Content = Check.Length(content ?? string.Empty, nameof(content), AgentFoundationsConsts.MaxArtifactContentLength) ?? string.Empty;
    }
}
