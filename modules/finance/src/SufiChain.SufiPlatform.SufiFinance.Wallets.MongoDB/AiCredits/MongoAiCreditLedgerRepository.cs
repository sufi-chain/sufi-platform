using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class MongoAiCreditLedgerRepository
    : MongoDbRepository<ISufiFinanceWalletsMongoDbContext, AiCreditLedger, Guid>, IAiCreditLedgerRepository
{
    public MongoAiCreditLedgerRepository(
        IMongoDbContextProvider<ISufiFinanceWalletsMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<AiCreditLedger?> FindBySubjectTenantAsync(
        Guid subjectTenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                ledger => ledger.SubjectTenantId == subjectTenantId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Guid>> ListSubjectTenantIdsAsync(
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .OrderBy(ledger => ledger.SubjectTenantId)
            .Skip(skipCount)
            .Take(maxResultCount)
            .Select(ledger => ledger.SubjectTenantId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
