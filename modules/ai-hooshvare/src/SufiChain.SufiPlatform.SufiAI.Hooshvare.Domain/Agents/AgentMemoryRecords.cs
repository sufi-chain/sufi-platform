using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentSemanticFactRecord : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string SubjectKind { get; protected set; } = string.Empty;

    public virtual string SubjectId { get; protected set; } = string.Empty;

    public virtual string FactKey { get; protected set; } = string.Empty;

    public virtual string FactValue { get; protected set; } = string.Empty;

    public virtual string Provenance { get; protected set; } = string.Empty;

    public virtual double Confidence { get; protected set; }

    public virtual DateTime? ExpiresAt { get; protected set; }

    protected AgentSemanticFactRecord()
    {
    }

    public AgentSemanticFactRecord(
        Guid id,
        Guid? tenantId,
        AgentMemorySubject subject,
        string key,
        string value,
        string provenance,
        double confidence,
        DateTime? expiresAt)
        : base(id)
    {
        TenantId = tenantId;
        SubjectKind = subject.Kind;
        SubjectId = subject.Id;
        FactKey = key;
        FactValue = value;
        Provenance = provenance;
        Confidence = confidence;
        ExpiresAt = expiresAt;
    }

    public virtual void SetValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A memory value is required.", nameof(value));
        }

        FactValue = value.Trim();
    }
}

public class AgentEpisodicMemoryRecord : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string SubjectKind { get; protected set; } = string.Empty;

    public virtual string SubjectId { get; protected set; } = string.Empty;

    public virtual string SourceKind { get; protected set; } = string.Empty;

    public virtual string SourceId { get; protected set; } = string.Empty;

    public virtual string Excerpt { get; protected set; } = string.Empty;

    public virtual DateTime ExpiresAt { get; protected set; }

    protected AgentEpisodicMemoryRecord()
    {
    }

    public AgentEpisodicMemoryRecord(
        Guid id,
        Guid? tenantId,
        AgentMemorySubject subject,
        string sourceKind,
        string sourceId,
        string excerpt,
        DateTime expiresAt)
        : base(id)
    {
        TenantId = tenantId;
        SubjectKind = subject.Kind;
        SubjectId = subject.Id;
        SourceKind = sourceKind;
        SourceId = sourceId;
        Excerpt = excerpt;
        ExpiresAt = expiresAt;
    }
}

public class AgentRunSharedMemoryRecord : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid RunId { get; protected set; }

    public virtual string SubjectKind { get; protected set; } = string.Empty;

    public virtual string SubjectId { get; protected set; } = string.Empty;

    public virtual string MemoryKey { get; protected set; } = string.Empty;

    public virtual string MemoryValue { get; protected set; } = string.Empty;

    protected AgentRunSharedMemoryRecord()
    {
    }

    public AgentRunSharedMemoryRecord(
        Guid id,
        Guid? tenantId,
        Guid runId,
        AgentMemorySubject subject,
        string key,
        string value)
        : base(id)
    {
        TenantId = tenantId;
        RunId = runId;
        SubjectKind = subject.Kind;
        SubjectId = subject.Id;
        MemoryKey = key;
        MemoryValue = value;
    }

    public virtual void SetValue(string value)
    {
        MemoryValue = value;
    }
}

public class AgentWorkingMemoryRecord : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string SubjectKind { get; protected set; } = string.Empty;

    public virtual string SubjectId { get; protected set; } = string.Empty;

    public virtual Guid HooshvareId { get; protected set; }

    public virtual Guid SessionId { get; protected set; }

    public virtual string Summary { get; protected set; } = string.Empty;

    protected AgentWorkingMemoryRecord()
    {
    }

    public AgentWorkingMemoryRecord(
        Guid id,
        Guid? tenantId,
        AgentMemorySubject subject,
        Guid hooshvareId,
        Guid sessionId,
        string summary)
        : base(id)
    {
        TenantId = tenantId;
        SubjectKind = subject.Kind;
        SubjectId = subject.Id;
        HooshvareId = hooshvareId;
        SessionId = sessionId;
        Summary = summary;
    }

    public virtual void SetSummary(string summary)
    {
        Summary = summary;
    }
}

public class AgentMemoryPolicyRecord : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual bool ExactFactsOnly { get; protected set; }

    public virtual int? MaxEpisodicDays { get; protected set; }

    public virtual int? MaxSemanticDays { get; protected set; }

    protected AgentMemoryPolicyRecord()
    {
    }

    public AgentMemoryPolicyRecord(Guid id, Guid? tenantId) : base(id)
    {
        TenantId = tenantId;
    }

    public virtual void Set(bool exactFactsOnly, int? maxEpisodicDays, int? maxSemanticDays)
    {
        _ = maxEpisodicDays;
        _ = maxSemanticDays;
        ExactFactsOnly = exactFactsOnly;
        MaxEpisodicDays = null;
        MaxSemanticDays = null;
    }
}

public class AgentMemoryErasureRecord : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string SubjectKind { get; protected set; } = string.Empty;

    public virtual string SubjectId { get; protected set; } = string.Empty;

    public virtual Guid? ActorUserId { get; protected set; }

    public virtual int RemovedCount { get; protected set; }

    protected AgentMemoryErasureRecord()
    {
    }

    public AgentMemoryErasureRecord(Guid id, Guid? tenantId, AgentMemorySubject subject, Guid? actorUserId, int removedCount)
        : base(id)
    {
        TenantId = tenantId;
        SubjectKind = subject.Kind;
        SubjectId = subject.Id;
        ActorUserId = actorUserId;
        RemovedCount = removedCount;
    }
}
