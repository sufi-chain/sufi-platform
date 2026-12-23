using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

/// <summary>
/// Single tenant-scoped robots.txt document.
/// </summary>
public class RobotsTxt : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Body { get; protected set; } = string.Empty;
    public bool IsSystem { get; protected set; }

    protected RobotsTxt() { }

    public RobotsTxt(Guid id, string body, Guid? tenantId = null, bool isSystem = false) : base(id)
    {
        TenantId = tenantId;
        IsSystem = isSystem;
        SetBody(body);
    }

    public virtual void SetBody(string body)
    {
        if (body.Length > CMSConsts.MaxRobotsBodyLength)
        {
            throw new BusinessException(CMSErrorCodes.RobotsTxtTooLarge).WithData("max", CMSConsts.MaxRobotsBodyLength);
        }
        Body = body;
    }
}
