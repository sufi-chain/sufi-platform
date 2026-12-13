using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

/// <summary>
/// Time-limited anonymous preview link for a page draft. Only the SHA-256 hash of the token is stored.
/// </summary>
public class CmsPreviewShareToken : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid PageId { get; protected set; }
    public string Culture { get; protected set; } = string.Empty;
    public string TokenHash { get; protected set; } = string.Empty;
    public DateTime ExpiresAt { get; protected set; }

    protected CmsPreviewShareToken() { }

    public CmsPreviewShareToken(Guid id, Guid pageId, string culture, string tokenHash, DateTime expiresAt, Guid? tenantId = null)
        : base(id)
    {
        TenantId = tenantId;
        PageId = pageId;
        Culture = Check.NotNullOrWhiteSpace(culture, nameof(culture), CMSConsts.MaxCultureLength);
        TokenHash = Check.NotNullOrWhiteSpace(tokenHash, nameof(tokenHash), CMSConsts.MaxHashLength);
        ExpiresAt = expiresAt;
    }

    public virtual bool IsValid(DateTime now) => ExpiresAt > now;

    public virtual void Revoke(DateTime now) => ExpiresAt = now;
}
