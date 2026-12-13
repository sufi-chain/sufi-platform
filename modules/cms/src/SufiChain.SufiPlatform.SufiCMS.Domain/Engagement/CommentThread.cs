using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public class CommentThread : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string TargetType { get; protected set; } = string.Empty;
    public Guid TargetId { get; protected set; }
    public CommentThreadStatus Status { get; protected set; }

    protected CommentThread() { }

    public CommentThread(Guid id, string targetType, Guid targetId, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        TargetType = Check.NotNullOrWhiteSpace(targetType, nameof(targetType), CMSConsts.MaxNameLength);
        TargetId = targetId;
        Status = CommentThreadStatus.Open;
    }

    public virtual void SetStatus(CommentThreadStatus status)
    {
        Status = status;
    }
}
