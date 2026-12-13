using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS.Seo
{
    public class PageSeoOverviewDto
    {
        public Guid PageId { get; set; }
        public PageKind Kind { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Culture { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public bool HasOgImage { get; set; }
        public string? CanonicalUrl { get; set; }
        public bool NoIndex { get; set; }
        public bool IsPublished { get; set; }
    }

    /// <summary>
    /// Anonymous redirect. It carries the path and status the public site applies and omits tenant and audit identity.
    /// </summary>
    public class PublicRedirectRuleDto
    {
        public string FromPath { get; set; } = string.Empty;
        public string ToPath { get; set; } = string.Empty;
        public RedirectType Type { get; set; }
    }

    public class RedirectRuleDto : FullAuditedEntityDto<Guid>
    {
        public Guid? TenantId { get; set; }
        public string FromPath { get; set; } = string.Empty;
        public string ToPath { get; set; } = string.Empty;
        public RedirectType Type { get; set; }
        public bool IsActive { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
    }

    public class CreateRedirectRuleDto
    {
        public string FromPath { get; set; } = string.Empty;
        public string ToPath { get; set; } = string.Empty;
        public RedirectType Type { get; set; } = RedirectType.Permanent;
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
    }

    public class UpdateRedirectRuleDto
    {
        public string ToPath { get; set; } = string.Empty;
        public RedirectType Type { get; set; } = RedirectType.Permanent;
        public bool IsActive { get; set; } = true;
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
    }

    public class RobotsTxtDto : EntityDto<Guid>
    {
        public string Body { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
    }

    public class UpdateRobotsTxtDto
    {
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// Public sitemap URL entry generated from published pages and posts, with culture alternates.
    /// </summary>
    public class SitemapUrlDto
    {
        public string Location { get; set; } = string.Empty;
        public DateTime? LastModified { get; set; }
        public double Priority { get; set; } = 0.5;
        public string ChangeFrequency { get; set; } = "weekly";
        public string? Culture { get; set; }
        public bool NoIndex { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public List<SitemapAlternateDto> Alternates { get; set; } = new List<SitemapAlternateDto>();
    }

    public class SitemapAlternateDto
    {
        public string Culture { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
    }
}
