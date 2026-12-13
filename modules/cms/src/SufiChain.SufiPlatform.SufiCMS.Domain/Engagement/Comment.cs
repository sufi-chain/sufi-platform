using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement;

public class Comment : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid CommentThreadId { get; protected set; }
    public Guid? AuthorUserId { get; protected set; }
    public string? AuthorName { get; protected set; }
    public string Body { get; protected set; } = string.Empty;
    public CommentStatus Status { get; protected set; }

    protected Comment() { }

    public Comment(
        Guid id,
        Guid commentThreadId,
        string body,
        Guid? tenantId = null,
        Guid? authorUserId = null,
        string? authorName = null) : base(id)
    {
        TenantId = tenantId;
        CommentThreadId = commentThreadId;
        AuthorUserId = authorUserId;
        AuthorName = authorName?.Trim();
        SetBody(body);
        Status = CommentStatus.Pending;
    }

    public virtual void SetBody(string body)
    {
        Body = Check.NotNullOrWhiteSpace(body, nameof(body), CMSConsts.MaxCommentBodyLength);
    }

    public virtual void SetStatus(CommentStatus status)
    {
        Status = status;
    }
}
