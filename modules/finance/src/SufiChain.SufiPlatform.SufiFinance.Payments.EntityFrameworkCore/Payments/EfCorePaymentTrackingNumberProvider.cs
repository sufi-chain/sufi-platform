using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Dependency(ReplaceServices = true)]
public class EfCorePaymentTrackingNumberProvider : IPaymentTrackingNumberProvider, ITransientDependency
{
    private const int MaxRetries = 10;
    private readonly IDbContextProvider<ISufiFinancePaymentsDbContext> _dbContextProvider;
    private readonly IGuidGenerator _guidGenerator;

    public EfCorePaymentTrackingNumberProvider(
        IDbContextProvider<ISufiFinancePaymentsDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
    {
        _dbContextProvider = dbContextProvider;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<long> GetNextAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < MaxRetries; attempt++)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            var sequence = await dbContext.PaymentTrackingNumberSequences
                .FirstOrDefaultAsync(item => item.TenantId == tenantId, cancellationToken);

            if (sequence == null)
            {
                sequence = new EfCorePaymentTrackingNumberSequence(_guidGenerator.Create(), tenantId, 0);
                dbContext.PaymentTrackingNumberSequences.Add(sequence);
            }

            var trackingNumber = sequence.GetNextNumber();
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                return trackingNumber;
            }
            catch (DbUpdateException)
            {
                dbContext.ChangeTracker.Clear();
            }
        }

        throw new AbpDbConcurrencyException(SufiFinancePaymentsErrorCodes.InvalidTrackingNumber);
    }
}
