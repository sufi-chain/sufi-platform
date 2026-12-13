using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Dependency(ReplaceServices = true)]
public class MongoPaymentTrackingNumberProvider : IPaymentTrackingNumberProvider, ITransientDependency
{
    private readonly IMongoDbContextProvider<ISufiFinancePaymentsMongoDbContext> _dbContextProvider;
    private readonly IGuidGenerator _guidGenerator;

    public MongoPaymentTrackingNumberProvider(
        IMongoDbContextProvider<ISufiFinancePaymentsMongoDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
    {
        _dbContextProvider = dbContextProvider;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<long> GetNextAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var collection = dbContext.PaymentTrackingNumberSequences;
        var filter = Builders<MongoPaymentTrackingNumberSequence>.Filter.Eq(
            sequence => sequence.TenantId,
            tenantId);
        var update = Builders<MongoPaymentTrackingNumberSequence>.Update
            .SetOnInsert(sequence => sequence.Id, _guidGenerator.Create())
            .SetOnInsert(sequence => sequence.TenantId, tenantId)
            .Inc(sequence => sequence.LastNumber, 1);
        var sequence = await collection.FindOneAndUpdateAsync(
            filter,
            update,
            new FindOneAndUpdateOptions<MongoPaymentTrackingNumberSequence>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After
            },
            cancellationToken);

        return sequence.LastNumber;
    }
}
