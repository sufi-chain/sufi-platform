using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentRunStep : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid RunId { get; protected set; }

    public virtual int Sequence { get; protected set; }

    public virtual AgentRunStepKind Kind { get; protected set; }

    public virtual AgentRunStepStatus Status { get; protected set; }

    public virtual string? ToolName { get; protected set; }

    public virtual string? Result { get; protected set; }

    public virtual string? Failure { get; protected set; }

    public virtual int FailureCount { get; protected set; }

    public virtual DateTime? CheckpointAt { get; protected set; }

    protected AgentRunStep()
    {
    }

    public AgentRunStep(Guid id, Guid? tenantId, Guid runId, int sequence, AgentRunStepKind kind)
        : base(id)
    {
        TenantId = tenantId;
        RunId = runId;
        Sequence = sequence;
        Kind = kind;
        Status = AgentRunStepStatus.Pending;
    }

    public virtual void Complete(string result, DateTime checkpointAt)
    {
        Status = AgentRunStepStatus.Completed;
        Result = Check.Length(result ?? string.Empty, nameof(result), AgentFoundationsConsts.MaxStepResultLength);
        Failure = null;
        CheckpointAt = checkpointAt;
    }

    public virtual void Fail(string failure, DateTime checkpointAt)
    {
        FailureCount++;
        Status = AgentRunStepStatus.Failed;
        Failure = Check.Length(failure ?? string.Empty, nameof(failure), AgentFoundationsConsts.MaxStepResultLength);
        CheckpointAt = checkpointAt;
    }

    public virtual void ReopenForRetry()
    {
        if (Status != AgentRunStepStatus.Failed)
        {
            return;
        }

        Status = AgentRunStepStatus.Pending;
        Failure = null;
    }
}
