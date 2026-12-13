using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions;

/// <summary>
/// A Hooshvare proposal (upload, image generation, style change, ...) that only the user can confirm from the UI.
/// </summary>
public class CmsPendingAction : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public CmsPendingActionKind Kind { get; protected set; }
    public Guid? PageId { get; protected set; }
    public string? Culture { get; protected set; }
    public string Summary { get; protected set; } = string.Empty;
    public string PayloadJson { get; protected set; } = "{}";
    public Guid RequestedByUserId { get; protected set; }
    public Guid? HooshvareSessionId { get; protected set; }
    public CmsPendingActionStatus Status { get; protected set; }
    public DateTime ExpiresAt { get; protected set; }
    public string? ResultJson { get; protected set; }
    public string? Error { get; protected set; }
    public DateTime? ResolvedAt { get; protected set; }

    protected CmsPendingAction() { }

    public CmsPendingAction(
        Guid id,
        CmsPendingActionKind kind,
        string summary,
        string payloadJson,
        Guid requestedByUserId,
        Guid? hooshvareSessionId,
        DateTime expiresAt,
        Guid? pageId = null,
        string? culture = null,
        Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        Kind = kind;
        RequestedByUserId = requestedByUserId;
        HooshvareSessionId = hooshvareSessionId;
        ExpiresAt = expiresAt;
        PageId = pageId;
        Culture = culture;
        Status = CmsPendingActionStatus.Pending;
        SetSummary(summary);
        SetPayload(payloadJson);
    }

    public virtual void SetSummary(string summary)
    {
        Summary = Check.NotNullOrWhiteSpace(summary, nameof(summary), CMSConsts.MaxDescriptionLength);
    }

    public virtual void SetPayload(string payloadJson)
    {
        EnsurePending();
        PayloadJson = Check.NotNullOrWhiteSpace(payloadJson, nameof(payloadJson), CMSConsts.MaxPayloadJsonLength);
    }

    public virtual bool IsExpired(DateTime now) => Status == CmsPendingActionStatus.Pending && ExpiresAt <= now;

    public virtual void Confirm(string? resultJson, DateTime now)
    {
        EnsurePending();
        Status = CmsPendingActionStatus.Confirmed;
        ResultJson = Check.Length(resultJson, nameof(resultJson), CMSConsts.MaxPayloadJsonLength);
        ResolvedAt = now;
    }

    public virtual void Reject(DateTime now, string? resultJson = null)
    {
        EnsurePending();
        Status = CmsPendingActionStatus.Rejected;
        ResultJson = Check.Length(resultJson, nameof(resultJson), CMSConsts.MaxPayloadJsonLength);
        ResolvedAt = now;
    }

    public virtual void Fail(string error, DateTime now, string? resultJson = null)
    {
        Status = CmsPendingActionStatus.Failed;
        Error = Check.Length(error, nameof(error), CMSConsts.MaxDescriptionLength);
        ResultJson = Check.Length(resultJson, nameof(resultJson), CMSConsts.MaxPayloadJsonLength);
        ResolvedAt = now;
    }

    public virtual void Expire(DateTime now)
    {
        if (Status == CmsPendingActionStatus.Pending)
        {
            Status = CmsPendingActionStatus.Expired;
            ResolvedAt = now;
        }
    }

    protected virtual void EnsurePending()
    {
        if (Status != CmsPendingActionStatus.Pending)
        {
            throw new BusinessException(CMSErrorCodes.PendingActionNotPending).WithData("Status", Status);
        }
    }
}
