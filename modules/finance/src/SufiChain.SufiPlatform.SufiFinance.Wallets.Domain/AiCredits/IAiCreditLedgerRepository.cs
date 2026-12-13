using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public interface IAiCreditLedgerRepository : IRepository<AiCreditLedger, Guid>
{
    Task<AiCreditLedger?> FindBySubjectTenantAsync(
        Guid subjectTenantId,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> ListSubjectTenantIdsAsync(
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);
}
