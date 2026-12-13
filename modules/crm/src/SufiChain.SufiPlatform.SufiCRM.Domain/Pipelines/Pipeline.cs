using SufiChain.SufiPlatform.SufiCRM.Deals;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Pipelines;

public class Pipeline : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public bool IsDefault { get; protected set; }

    protected Pipeline() { }

    public Pipeline(Guid id, Guid? tenantId, string name, bool isDefault = false)
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
        IsDefault = isDefault;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: CrmDealConsts.MaxPipelineNameLength);
    }

    public virtual void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
    }
}
