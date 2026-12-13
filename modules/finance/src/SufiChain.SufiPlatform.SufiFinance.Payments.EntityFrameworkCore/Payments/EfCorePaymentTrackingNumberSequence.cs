using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class EfCorePaymentTrackingNumberSequence : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public long LastNumber { get; protected set; }

    protected EfCorePaymentTrackingNumberSequence()
    {
    }

    public EfCorePaymentTrackingNumberSequence(Guid id, Guid? tenantId, long lastNumber)
        : base(id)
    {
        TenantId = tenantId;
        LastNumber = lastNumber;
    }

    public virtual long GetNextNumber()
    {
        return ++LastNumber;
    }
}
