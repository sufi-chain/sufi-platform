using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>
/// Snapshot of a page variant draft (or of the site-level CSS/JS when <see cref="PageId"/> is null).
/// </summary>
public class PageRevision : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid? PageId { get; protected set; }
    public string Culture { get; protected set; } = string.Empty;
    public string Html { get; protected set; } = string.Empty;
    public string? Css { get; protected set; }
    public string? Js { get; protected set; }
    public PageRevisionSource Source { get; protected set; }
    public DateTime LastSavedAt { get; protected set; }

    protected PageRevision() { }

    public PageRevision(
        Guid id,
        Guid? pageId,
        string culture,
        string html,
        string? css,
        string? js,
        PageRevisionSource source,
        DateTime now,
        Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        PageId = pageId;
        Culture = culture?.Trim() ?? string.Empty;
        Source = source;
        Update(html, css, js, now);
    }

    public virtual bool CanMerge(Guid? userId, PageRevisionSource source, DateTime now)
    {
        return userId.HasValue
               && CreatorId == userId
               && Source == source
               && source != PageRevisionSource.Publish
               && now - LastSavedAt <= TimeSpan.FromMinutes(CMSConsts.AutosaveMergeWindowMinutes);
    }

    public virtual void Update(string html, string? css, string? js, DateTime now)
    {
        Html = Check.Length(html ?? string.Empty, nameof(html), CMSConsts.MaxHtmlLength) ?? string.Empty;
        Css = Check.Length(css, nameof(css), CMSConsts.MaxCssLength);
        Js = Check.Length(js, nameof(js), CMSConsts.MaxJsLength);
        LastSavedAt = now;
    }
}
