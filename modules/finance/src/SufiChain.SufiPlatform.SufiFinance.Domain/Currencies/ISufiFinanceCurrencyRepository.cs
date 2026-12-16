using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public interface ISufiFinanceCurrencyRepository : IRepository<Currency, Guid>
{
    Task<Currency?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<List<Currency>> GetListAsync(string? filter, int skipCount, int maxResultCount, string sorting, CancellationToken cancellationToken = default);
    Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default);
    Task<bool> IsReferencedAsBaseUnitAsync(string code, Guid exceptId, CancellationToken cancellationToken = default);
}
