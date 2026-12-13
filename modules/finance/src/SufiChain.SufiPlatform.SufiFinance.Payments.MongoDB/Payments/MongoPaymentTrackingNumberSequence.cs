using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class MongoPaymentTrackingNumberSequence : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public long LastNumber { get; protected set; }

    protected MongoPaymentTrackingNumberSequence()
    {
    }

    public MongoPaymentTrackingNumberSequence(Guid id, Guid? tenantId)
        : base(id)
    {
        TenantId = tenantId;
    }
}
