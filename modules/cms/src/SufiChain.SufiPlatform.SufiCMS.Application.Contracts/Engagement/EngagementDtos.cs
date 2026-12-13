using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement
{
    public class CommentThreadDto : FullAuditedEntityDto<Guid>
    {
        public Guid? TenantId { get; set; }
        public string TargetType { get; set; } = string.Empty;
        public Guid TargetId { get; set; }
        public CommentThreadStatus Status { get; set; }
    }

    public class CommentDto : FullAuditedEntityDto<Guid>
    {
        public Guid? TenantId { get; set; }
        public Guid CommentThreadId { get; set; }
        public Guid? AuthorUserId { get; set; }
        public string? AuthorName { get; set; }
        public string Body { get; set; } = string.Empty;
        public CommentStatus Status { get; set; }
    }

    /// <summary>
    /// Anonymous comment. It carries the public text and omits tenant, author user id, and audit identity.
    /// </summary>
    public class PublicCommentDto
    {
        public Guid Id { get; set; }
        public string? AuthorName { get; set; }
        public string Body { get; set; } = string.Empty;
        public DateTime CreationTime { get; set; }
    }

    public class ReactionSummaryDto
    {
        public string Kind { get; set; } = string.Empty;
        public long Count { get; set; }
    }

    public class RatingSummaryDto
    {
        public long Count { get; set; }
        public double Average { get; set; }
    }

    public class EngagementSummaryDto
    {
        public bool IsEnabled { get; set; }
        public Guid PageId { get; set; }
        public List<PublicCommentDto> Comments { get; set; } = new();
        public List<ReactionSummaryDto> Reactions { get; set; } = new();
        public RatingSummaryDto Rating { get; set; } = new();
    }

    public class CreateCommentDto
    {
        public Guid PageId { get; set; }
        public string? AuthorName { get; set; }
        public string Body { get; set; } = string.Empty;
    }

    public class ReactToContentDto
    {
        public Guid PageId { get; set; }
        public string Kind { get; set; } = "like";
    }

    public class RateContentDto
    {
        public Guid PageId { get; set; }
        public int Value { get; set; }
        public string? SessionKey { get; set; }
    }

    public class ModerateCommentDto
    {
        public CommentStatus Status { get; set; }
    }

    public class GetCommentsInput : PagedResultRequestDto
    {
        public CommentStatus? Status { get; set; }
        public Guid? PageId { get; set; }
    }
}
