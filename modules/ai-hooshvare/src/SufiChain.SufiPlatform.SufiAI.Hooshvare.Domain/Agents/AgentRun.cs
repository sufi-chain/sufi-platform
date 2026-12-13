using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Durable agent run. Checkpoints are the completed steps. A stale fencing token cannot advance the run.
/// </summary>
public class AgentRun : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid? UserId { get; protected set; }

    public virtual string Request { get; protected set; } = string.Empty;

    public virtual string? RequestIdempotencyKey { get; protected set; }

    public virtual string RoutedAgentKey { get; protected set; } = string.Empty;

    public virtual AgentRunStatus Status { get; protected set; }

    public virtual string? Outcome { get; protected set; }

    public virtual string? PartialResult { get; protected set; }

    public virtual int PromptTokens { get; protected set; }

    public virtual int CompletionTokens { get; protected set; }

    public virtual int MaxRetries { get; protected set; }

    public virtual long LeaseFencingToken { get; protected set; }

    public virtual string? LeaseOwner { get; protected set; }

    public virtual string? PendingApprovalToolName { get; protected set; }

    public virtual string? PendingApprovalIdempotencyKey { get; protected set; }

    public virtual bool PendingApprovalGranted { get; protected set; }

    public virtual ICollection<AgentRunStep> Steps { get; protected set; } = new List<AgentRunStep>();

    public virtual ICollection<AgentRunArtifact> Artifacts { get; protected set; } = new List<AgentRunArtifact>();

    public virtual ICollection<AgentRunAuditEntry> AuditTrail { get; protected set; } = new List<AgentRunAuditEntry>();

    public virtual ICollection<AgentRunSideEffect> SideEffects { get; protected set; } = new List<AgentRunSideEffect>();

    protected AgentRun()
    {
    }

    public AgentRun(
        Guid id,
        Guid? tenantId,
        Guid? userId,
        string request,
        string routedAgentKey,
        int stepCount,
        int maxRetries,
        IGuidGenerator guidGenerator,
        string? requestIdempotencyKey = null,
        IReadOnlyList<AgentRunStepKind>? stepKinds = null)
        : base(id)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        TenantId = tenantId;
        UserId = userId;
        Request = Check.NotNullOrWhiteSpace(request, nameof(request), AgentFoundationsConsts.MaxRequestLength);
        RoutedAgentKey = Check.NotNullOrWhiteSpace(routedAgentKey, nameof(routedAgentKey), AgentFoundationsConsts.MaxAgentKeyLength);
        MaxRetries = maxRetries < 0 ? 0 : maxRetries;
        RequestIdempotencyKey = string.IsNullOrWhiteSpace(requestIdempotencyKey)
            ? null
            : Check.Length(requestIdempotencyKey.Trim(), nameof(requestIdempotencyKey), AgentFoundationsConsts.MaxIdempotencyKeyLength);
        Status = AgentRunStatus.Running;
        if (stepCount < 1 || (stepKinds != null && stepKinds.Count != stepCount))
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope);
        }

        for (var sequence = 1; sequence <= stepCount; sequence++)
        {
            var kind = stepKinds == null ? AgentRunStepKind.ToolCall : stepKinds[sequence - 1];
            Steps.Add(new AgentRunStep(guidGenerator.Create(), tenantId, id, sequence, kind));
        }
    }

    public virtual long AcquireLease(string workerId)
    {
        LeaseOwner = Check.NotNullOrWhiteSpace(workerId, nameof(workerId), AgentFoundationsConsts.MaxWorkerIdLength);
        LeaseFencingToken++;
        return LeaseFencingToken;
    }

    public virtual bool HoldsLease(string workerId, long fencingToken)
    {
        return string.Equals(LeaseOwner, workerId, StringComparison.Ordinal)
            && LeaseFencingToken == fencingToken;
    }

    public virtual IReadOnlyList<int> PendingSequences()
    {
        return Steps.Where(step => step.Status == AgentRunStepStatus.Pending)
            .OrderBy(step => step.Sequence)
            .Select(step => step.Sequence)
            .ToList();
    }

    public virtual bool CompleteStep(
        int sequence,
        string result,
        string workerId,
        long fencingToken,
        DateTime checkpointAt,
        IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        if (!HoldsLease(workerId, fencingToken) || !CanCheckpoint())
        {
            return false;
        }

        var step = FindStep(sequence);
        if (step.Status != AgentRunStepStatus.Pending)
        {
            return false;
        }

        step.Complete(result, checkpointAt);
        AddAudit(guidGenerator, checkpointAt, "Checkpoint", "step " + sequence);
        if (Steps.All(item => item.Status == AgentRunStepStatus.Completed))
        {
            Status = AgentRunStatus.Completed;
            Outcome = JoinResults();
            AddAudit(guidGenerator, checkpointAt, "Completed", Outcome);
        }

        return true;
    }

    public virtual IReadOnlyList<int> ResumePending(
        string workerId,
        long fencingToken,
        DateTime checkpointAt,
        IGuidGenerator guidGenerator,
        Func<AgentRunStep, string> execute)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        if (!HoldsLease(workerId, fencingToken) || !CanCheckpoint())
        {
            return Array.Empty<int>();
        }

        var ran = new List<int>();
        foreach (var step in Steps.Where(item => item.Status == AgentRunStepStatus.Pending).OrderBy(item => item.Sequence))
        {
            var result = execute(step);
            step.Complete(result, checkpointAt);
            ran.Add(step.Sequence);
            AddAudit(guidGenerator, checkpointAt, "Checkpoint", "step " + step.Sequence);
        }

        if (ran.Count > 0 && Steps.All(item => item.Status == AgentRunStepStatus.Completed))
        {
            Status = AgentRunStatus.Completed;
            Outcome = JoinResults();
            AddAudit(guidGenerator, checkpointAt, "Completed", Outcome);
        }

        return ran;
    }

    public virtual bool FailStep(
        int sequence,
        string failure,
        string workerId,
        long fencingToken,
        DateTime checkpointAt,
        IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        if (!HoldsLease(workerId, fencingToken))
        {
            return false;
        }

        var step = FindStep(sequence);
        step.Fail(failure, checkpointAt);
        PartialResult = Check.Length(
            string.Join(
                "\n",
                Steps.Where(item => item.Status == AgentRunStepStatus.Completed)
                    .OrderBy(item => item.Sequence)
                    .Select(item => item.Result)),
            nameof(PartialResult),
            AgentFoundationsConsts.MaxOutcomeLength);
        Status = step.FailureCount > MaxRetries ? AgentRunStatus.DeadLetter : AgentRunStatus.Failed;
        AddAudit(guidGenerator, checkpointAt, Status.ToString(), failure);
        return true;
    }

    public virtual string ApplySideEffect(Guid effectId, string idempotencyKey, Func<string> apply)
    {
        var existing = SideEffects.FirstOrDefault(item =>
            string.Equals(item.IdempotencyKey, idempotencyKey, StringComparison.Ordinal));
        if (existing != null)
        {
            return existing.Result;
        }

        var result = apply();
        SideEffects.Add(new AgentRunSideEffect(effectId, TenantId, Id, idempotencyKey, result));
        return result;
    }

    public virtual void SuspendForApproval(string toolName, string idempotencyKey, DateTime occurredAt, IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        PendingApprovalToolName = toolName;
        PendingApprovalIdempotencyKey = idempotencyKey;
        PendingApprovalGranted = false;
        Status = AgentRunStatus.Suspended;
        AddAudit(guidGenerator, occurredAt, "Suspended", toolName);
    }

    public virtual void ApprovePending(DateTime occurredAt, IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        if (Status != AgentRunStatus.Suspended)
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
        }

        PendingApprovalGranted = true;
        Status = AgentRunStatus.Running;
        AddAudit(guidGenerator, occurredAt, "Approved", PendingApprovalToolName);
    }

    public virtual void SuspendForQuestion(string questionKey, string messageId, DateTime occurredAt, IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        PendingApprovalToolName = Check.NotNullOrWhiteSpace(questionKey, nameof(questionKey), AgentFoundationsConsts.MaxToolNameLength);
        PendingApprovalIdempotencyKey = Check.NotNullOrWhiteSpace(messageId, nameof(messageId), AgentFoundationsConsts.MaxIdempotencyKeyLength);
        PendingApprovalGranted = false;
        Status = AgentRunStatus.Suspended;
        AddAudit(guidGenerator, occurredAt, "Question", questionKey);
    }

    public virtual void RecordAudit(string action, string? detail, DateTime occurredAt, IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        AddAudit(guidGenerator, occurredAt, action, detail);
    }

    public virtual void RejectPending(DateTime occurredAt, IGuidGenerator guidGenerator)
    {
        Check.NotNull(guidGenerator, nameof(guidGenerator));
        if (Status != AgentRunStatus.Suspended)
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
        }

        PendingApprovalGranted = false;
        Status = AgentRunStatus.Failed;
        AddAudit(guidGenerator, occurredAt, "Rejected", AgentToolGovernanceMessages.ApprovalRejected);
    }

    public virtual string? TryApplyApprovedSideEffect(Guid effectId, Func<string> apply)
    {
        if (!PendingApprovalGranted || string.IsNullOrWhiteSpace(PendingApprovalIdempotencyKey))
        {
            return null;
        }

        return ApplySideEffect(effectId, PendingApprovalIdempotencyKey, apply);
    }

    public virtual void AddTokens(int promptTokens, int completionTokens)
    {
        PromptTokens += promptTokens;
        CompletionTokens += completionTokens;
    }

    public virtual void AddArtifact(Guid artifactId, string name, string content)
    {
        Artifacts.Add(new AgentRunArtifact(artifactId, TenantId, Id, name, content));
    }

    public virtual AgentRunStatus ApplyCommand(AgentRunCommand command, string workerId, long? fencingToken)
    {
        switch (command)
        {
            case AgentRunCommand.Start:
                if (Status is AgentRunStatus.Cancelled or AgentRunStatus.Completed or AgentRunStatus.DeadLetter or AgentRunStatus.Failed)
                {
                    return Status;
                }

                if (Status == AgentRunStatus.Suspended)
                {
                    return Status;
                }

                Status = AgentRunStatus.Running;
                return Status;

            case AgentRunCommand.Cancel:
                if (Status is AgentRunStatus.Completed or AgentRunStatus.DeadLetter or AgentRunStatus.Cancelled)
                {
                    return Status;
                }

                Status = AgentRunStatus.Cancelled;
                return Status;

            case AgentRunCommand.Resume:
                if (Status is AgentRunStatus.Completed or AgentRunStatus.Cancelled or AgentRunStatus.DeadLetter)
                {
                    return Status;
                }

                if (fencingToken is null || !HoldsLease(workerId, fencingToken.Value))
                {
                    return Status;
                }

                if (Status == AgentRunStatus.Failed)
                {
                    ReopenRetryableFailures();
                    Status = AgentRunStatus.Running;
                }

                return Status;

            default:
                return Status;
        }
    }

    public virtual AgentRunCompletedEto ToCompletedEto(DateTime occurredAt)
    {
        if (Status != AgentRunStatus.Completed)
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotCompleted);
        }

        return new AgentRunCompletedEto
        {
            RunId = Id,
            TenantId = TenantId,
            UserId = UserId,
            RoutedAgentKey = RoutedAgentKey,
            Outcome = Outcome,
            PromptTokens = PromptTokens,
            CompletionTokens = CompletionTokens,
            OccurredAt = occurredAt,
            Source = "SufiAI.Hooshvare",
            SourceId = Id.ToString()
        };
    }

    private string JoinResults()
    {
        var joined = string.Join("\n", Steps.OrderBy(item => item.Sequence).Select(item => item.Result));
        return Check.Length(joined, nameof(Outcome), AgentFoundationsConsts.MaxOutcomeLength) ?? string.Empty;
    }

    private bool CanCheckpoint()
    {
        return Status is not (
            AgentRunStatus.Cancelled
            or AgentRunStatus.DeadLetter
            or AgentRunStatus.Completed
            or AgentRunStatus.Suspended
            or AgentRunStatus.Failed);
    }

    private void ReopenRetryableFailures()
    {
        foreach (var step in Steps)
        {
            if (step.Status == AgentRunStepStatus.Failed && step.FailureCount <= MaxRetries)
            {
                step.ReopenForRetry();
            }
        }
    }

    private AgentRunStep FindStep(int sequence)
    {
        return Steps.First(step => step.Sequence == sequence);
    }

    private void AddAudit(IGuidGenerator guidGenerator, DateTime occurredAt, string action, string? detail)
    {
        AuditTrail.Add(new AgentRunAuditEntry(guidGenerator.Create(), TenantId, Id, occurredAt, action, detail));
    }
}
