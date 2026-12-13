using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareContextTurn : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }
    public virtual Guid SessionId { get; protected set; }
    public virtual Guid HooshvareId { get; protected set; }
    public virtual Guid WorkspaceId { get; protected set; }
    public virtual string WorkspaceName { get; protected set; } = string.Empty;
    public virtual string? Model { get; protected set; }
    public virtual int? InputTokens { get; protected set; }
    public virtual int? OutputTokens { get; protected set; }
    public virtual int? TotalTokens { get; protected set; }
    public virtual int EstimatedInputTokens { get; protected set; }
    public virtual bool WebResearchAttempted { get; set; }
    public virtual bool UsedWebResearch { get; set; }
    public virtual int WebSourceCount { get; set; }
    public virtual long WebResearchDurationMs { get; set; }
    public virtual int WebFetchSuccessCount { get; set; }
    public virtual int WebFetchFailureCount { get; set; }
    public virtual string? WebResearchFailureCode { get; set; }
    public virtual bool UsedRag { get; protected set; }
    public virtual bool UsedMcp { get; protected set; }
    public virtual long DurationMs { get; protected set; }
    public virtual string Status { get; protected set; } = "Success";
    public virtual string? ErrorMessage { get; protected set; }

    protected HooshvareContextTurn()
    {
    }

    public HooshvareContextTurn(
        Guid id,
        Guid? tenantId,
        Guid sessionId,
        Guid hooshvareId,
        Guid workspaceId,
        string workspaceName,
        string? model,
        int estimatedInputTokens,
        bool usedRag,
        bool usedMcp,
        long durationMs,
        string status,
        string? errorMessage = null)
        : base(id)
    {
        TenantId = tenantId;
        SessionId = sessionId;
        HooshvareId = hooshvareId;
        WorkspaceId = workspaceId;
        WorkspaceName = workspaceName;
        Model = model;
        EstimatedInputTokens = estimatedInputTokens;
        UsedRag = usedRag;
        UsedMcp = usedMcp;
        DurationMs = durationMs;
        Status = status;
        ErrorMessage = errorMessage;
    }

    public virtual void SetUsage(int? inputTokens, int? outputTokens, int? totalTokens)
    {
        InputTokens = inputTokens;
        OutputTokens = outputTokens;
        TotalTokens = totalTokens ?? (inputTokens.HasValue || outputTokens.HasValue
            ? (inputTokens ?? 0) + (outputTokens ?? 0)
            : null);
    }
}
