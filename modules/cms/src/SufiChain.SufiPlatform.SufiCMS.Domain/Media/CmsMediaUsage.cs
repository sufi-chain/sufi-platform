using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

/// <summary>
/// Reference from a page variant to a File Manager file. Rebuilt on every draft save and publish.
/// </summary>
public class CmsMediaUsage : BasicAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid FileId { get; protected set; }
    public Guid PageId { get; protected set; }
    public string Culture { get; protected set; } = string.Empty;
    public CmsMediaUsageKind Kind { get; protected set; }

    protected CmsMediaUsage() { }

    public CmsMediaUsage(Guid id, Guid fileId, Guid pageId, string culture, CmsMediaUsageKind kind, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        FileId = fileId;
        PageId = pageId;
        Culture = culture;
        Kind = kind;
    }
}
