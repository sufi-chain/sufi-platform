using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class EfCoreAiCreditLedgerRepository
    : EfCoreRepository<ISufiFinanceWalletsDbContext, AiCreditLedger, Guid>, IAiCreditLedgerRepository
{
    public EfCoreAiCreditLedgerRepository(IDbContextProvider<ISufiFinanceWalletsDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<AiCreditLedger>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).Include(ledger => ledger.IncludedLots);
    }

    public virtual async Task<AiCreditLedger?> FindBySubjectTenantAsync(
        Guid subjectTenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(
                ledger => ledger.SubjectTenantId == subjectTenantId,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Guid>> ListSubjectTenantIdsAsync(
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .OrderBy(ledger => ledger.SubjectTenantId)
            .Skip(skipCount)
            .Take(maxResultCount)
            .Select(ledger => ledger.SubjectTenantId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
