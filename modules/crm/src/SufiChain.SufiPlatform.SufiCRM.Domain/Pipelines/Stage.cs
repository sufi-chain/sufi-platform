using SufiChain.SufiPlatform.SufiCRM.Deals;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Pipelines;

public class Stage : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid PipelineId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public int SortOrder { get; protected set; }

    protected Stage() { }

    public Stage(Guid id, Guid? tenantId, Guid pipelineId, string name, int sortOrder)
        : base(id)
    {
        TenantId = tenantId;
        PipelineId = pipelineId;
        SetName(name);
        SortOrder = sortOrder;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: CrmDealConsts.MaxStageNameLength);
    }

    public virtual void SetSortOrder(int sortOrder)
    {
        SortOrder = sortOrder;
    }
}
