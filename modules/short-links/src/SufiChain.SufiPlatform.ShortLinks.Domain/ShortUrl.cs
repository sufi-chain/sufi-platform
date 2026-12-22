using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.ShortLinks;

public class ShortUrl : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public string ShortCode { get; protected set; } = string.Empty;

    public string DestinationUrl { get; protected set; } = string.Empty;

    public DateTime? ExpiresAt { get; protected set; }

    public int ClickCount { get; protected set; }

    public DateTime? LastAccessedAt { get; protected set; }

    public bool IsActive { get; protected set; }

    public string CreatedByModule { get; protected set; } = string.Empty;

    public string? Description { get; protected set; }

    protected ShortUrl()
    {
    }

    public ShortUrl(
        Guid id,
        string shortCode,
        string destinationUrl,
        string createdByModule,
        DateTime? expiresAt = null,
        string? description = null,
        Guid? tenantId = null)
        : base(id)
    {
        TenantId = tenantId;
        ShortCode = Check.NotNullOrWhiteSpace(shortCode, nameof(shortCode), ShortLinksConsts.ShortUrl.MaxShortCodeLength);
        DestinationUrl = Check.NotNullOrWhiteSpace(destinationUrl, nameof(destinationUrl), ShortLinksConsts.ShortUrl.MaxDestinationUrlLength);
        CreatedByModule = Check.NotNullOrWhiteSpace(createdByModule, nameof(createdByModule), ShortLinksConsts.ShortUrl.MaxCreatedByModuleLength);
        ExpiresAt = expiresAt;
        SetDescription(description);
        IsActive = true;
        ClickCount = 0;
    }

    public virtual void SetDestination(string destinationUrl)
    {
        DestinationUrl = Check.NotNullOrWhiteSpace(destinationUrl, nameof(destinationUrl), ShortLinksConsts.ShortUrl.MaxDestinationUrlLength);
    }

    public virtual void SetExpiration(DateTime? expiresAt)
    {
        ExpiresAt = expiresAt;
    }

    public virtual void SetDescription(string? description)
    {
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : Check.Length(description.Trim(), nameof(description), ShortLinksConsts.ShortUrl.MaxDescriptionLength);
    }

    public virtual void SetActive(bool isActive)
    {
        IsActive = isActive;
    }
}
