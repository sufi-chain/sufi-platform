using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>
/// A page, post, template or partial. Content lives in per-culture <see cref="PageVariant"/> rows.
/// </summary>
public class Page : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public PageKind Kind { get; protected set; }
    public string Slug { get; protected set; } = string.Empty;
    public PageStatus Status { get; protected set; }
    public DateTime? PublishedAt { get; protected set; }
    public DateTime? ScheduledAt { get; protected set; }
    public DateTime? ExpiresAt { get; protected set; }
    public Guid? AuthorUserId { get; protected set; }
    public string DefaultCulture { get; protected set; } = string.Empty;
    public Guid? TemplateId { get; protected set; }
    public bool IsSectionTemplate { get; protected set; }
    public bool ShowInNavigation { get; protected set; }
    public int NavigationOrder { get; protected set; }

    /// <summary>
    /// When false, the public trail stays in the page for search engines and is not shown.
    /// New and existing pages stay hidden until an editor turns this on.
    /// </summary>
    public bool ShowBreadcrumb { get; protected set; }
    public Guid? EditLockUserId { get; protected set; }
    public DateTime? EditLockExpiresAt { get; protected set; }
    public virtual ICollection<PageVariant> Variants { get; protected set; } = new List<PageVariant>();

    protected Page() { }

    public Page(
        Guid id,
        PageKind kind,
        string slug,
        string defaultCulture,
        Guid? tenantId = null,
        Guid? authorUserId = null) : base(id)
    {
        TenantId = tenantId;
        Kind = kind;
        SetSlug(slug);
        SetDefaultCulture(defaultCulture);
        AuthorUserId = authorUserId;
        Status = PageStatus.Draft;
    }

    public virtual void SetSlug(string slug)
    {
        Slug = NormalizeSlug(Check.NotNullOrWhiteSpace(slug, nameof(slug), CMSConsts.MaxSlugLength));
    }

    public virtual void SetDefaultCulture(string culture)
    {
        DefaultCulture = Check.NotNullOrWhiteSpace(culture, nameof(culture), CMSConsts.MaxCultureLength).Trim();
    }

    public virtual void SetAuthor(Guid? authorUserId) => AuthorUserId = authorUserId;

    public virtual void SetTemplate(Guid? templateId)
    {
        if (templateId == Id)
        {
            throw new BusinessException(CMSErrorCodes.PageCannotUseItselfAsTemplate);
        }

        TemplateId = templateId;
    }

    public virtual void SetSectionTemplate(bool isSectionTemplate)
    {
        IsSectionTemplate = Kind == PageKind.Partial && isSectionTemplate;
    }

    public virtual void SetNavigation(bool showInNavigation, int order)
    {
        ShowInNavigation = showInNavigation;
        NavigationOrder = order;
    }

    public virtual void SetBreadcrumb(bool showBreadcrumb) => ShowBreadcrumb = showBreadcrumb;

    public virtual PageVariant? FindVariant(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        return Variants.FirstOrDefault(v => string.Equals(v.Culture, culture, StringComparison.OrdinalIgnoreCase));
    }

    public virtual PageVariant GetDefaultVariant()
    {
        return FindVariant(DefaultCulture) ?? Variants.First();
    }

    public virtual PageVariant AddVariant(Guid variantId, string culture, string title)
    {
        var existing = FindVariant(culture);
        if (existing != null)
        {
            return existing;
        }

        var variant = new PageVariant(variantId, Id, culture, title, TenantId);
        Variants.Add(variant);
        return variant;
    }

    public virtual void RemoveVariant(string culture)
    {
        var variant = FindVariant(culture);
        if (variant != null && !string.Equals(variant.Culture, DefaultCulture, StringComparison.OrdinalIgnoreCase))
        {
            Variants.Remove(variant);
        }
    }

    /// <summary>Publishes one variant (or all when <paramref name="culture"/> is null).</summary>
    public virtual IReadOnlyList<PageVariant> Publish(DateTime now, Func<PageVariant, string> hash, string? culture = null)
    {
        var targets = culture == null
            ? Variants.ToList()
            : Variants.Where(v => string.Equals(v.Culture, culture, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var variant in targets)
        {
            variant.Publish(hash(variant), now);
        }

        Status = PageStatus.Published;
        PublishedAt ??= now;
        ScheduledAt = null;
        return targets;
    }

    public virtual void Unpublish()
    {
        Status = PageStatus.Unpublished;
        ScheduledAt = null;
        foreach (var variant in Variants)
        {
            variant.Unpublish();
        }
    }

    public virtual void Schedule(DateTime publishAt, DateTime? expiresAt)
    {
        EnsureExpiryAfter(publishAt, expiresAt);

        ScheduledAt = publishAt;
        ExpiresAt = expiresAt;
        if (Status != PageStatus.Published)
        {
            Status = PageStatus.Scheduled;
        }
    }

    public virtual void SetExpiry(DateTime? expiresAt)
    {
        var anchor = PublishedAt ?? ScheduledAt;
        if (anchor.HasValue)
        {
            EnsureExpiryAfter(anchor.Value, expiresAt);
        }

        ExpiresAt = expiresAt;
    }

    public static void EnsureExpiryAfter(DateTime publishAt, DateTime? expiresAt)
    {
        if (expiresAt.HasValue && expiresAt.Value <= publishAt)
        {
            throw new BusinessException(CMSErrorCodes.InvalidScheduleWindow);
        }
    }

    public virtual void ClearSchedule()
    {
        ScheduledAt = null;
        if (Status == PageStatus.Scheduled)
        {
            Status = PageStatus.Draft;
        }
    }

    public virtual bool IsLive(DateTime now)
    {
        return Status == PageStatus.Published && (!ExpiresAt.HasValue || ExpiresAt.Value > now);
    }

    public virtual bool IsLockedByOther(Guid userId, DateTime now)
    {
        return EditLockUserId.HasValue
               && EditLockUserId.Value != userId
               && EditLockExpiresAt.HasValue
               && EditLockExpiresAt.Value > now;
    }

    public virtual void AcquireLock(Guid userId, DateTime now)
    {
        EditLockUserId = userId;
        EditLockExpiresAt = now.AddMinutes(CMSConsts.EditLockMinutes);
    }

    public virtual void ReleaseLock(Guid userId)
    {
        if (EditLockUserId == userId)
        {
            EditLockUserId = null;
            EditLockExpiresAt = null;
        }
    }

    public static string NormalizeSlug(string slug)
    {
        var trimmed = slug.Trim().Trim('/').ToLowerInvariant();
        var chars = trimmed.Select(c => char.IsWhiteSpace(c) ? '-' : c).ToArray();
        return new string(chars);
    }
}
