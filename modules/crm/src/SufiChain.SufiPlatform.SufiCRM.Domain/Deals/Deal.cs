using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Deals;

public class Deal : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Title { get; protected set; } = string.Empty;
    public Guid? CompanyId { get; protected set; }
    public Guid? ContactId { get; protected set; }
    public Guid PipelineId { get; protected set; }
    public Guid StageId { get; protected set; }
    public decimal? Amount { get; protected set; }
    public string? Currency { get; protected set; }
    public DealStatus Status { get; protected set; }

    protected Deal() { }

    public Deal(
        Guid id,
        Guid? tenantId,
        string title,
        Guid pipelineId,
        Guid stageId,
        Guid? companyId = null,
        Guid? contactId = null,
        decimal? amount = null,
        string? currency = null)
        : base(id)
    {
        TenantId = tenantId;
        PipelineId = pipelineId;
        StageId = stageId;
        Status = DealStatus.Open;
        SetTitle(title);
        SetRelations(companyId, contactId);
        SetAmount(amount, currency);
    }

    public virtual void SetTitle(string title)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), maxLength: CrmDealConsts.MaxDealTitleLength);
    }

    public virtual void SetRelations(Guid? companyId, Guid? contactId)
    {
        CompanyId = companyId;
        ContactId = contactId;
    }

    public virtual void SetAmount(decimal? amount, string? currency)
    {
        Amount = amount;
        Currency = string.IsNullOrWhiteSpace(currency)
            ? null
            : Check.Length(currency.Trim(), nameof(currency), CrmDealConsts.MaxCurrencyLength);
    }

    public virtual void MoveTo(Guid pipelineId, Guid stageId)
    {
        PipelineId = pipelineId;
        StageId = stageId;
    }

    public virtual void SetStatus(DealStatus status)
    {
        Status = status;
    }
}
