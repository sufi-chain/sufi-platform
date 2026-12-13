using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IChartOfAccountsRepository : IRepository<ChartOfAccounts, Guid>
{
    Task<List<ChartOfAccounts>> GetListAsync(
        string? filter,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default);
}

public interface IDimensionRepository : IRepository<Dimension, Guid>
{
    Task<Dimension?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<List<Dimension>> GetListAsync(
        string? filter,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default);
}

public interface IFiscalYearRepository : IRepository<FiscalYear, Guid>
{
    Task<FiscalYear?> FindByPeriodIdAsync(
        Guid fiscalPeriodId,
        CancellationToken cancellationToken = default);

    Task<List<FiscalYear>> GetListAsync(
        string? filter,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default);
}

public interface IJournalRepository : IRepository<Journal, Guid>
{
    Task<Journal?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<List<Journal>> GetListAsync(
        string? filter,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(string? filter, CancellationToken cancellationToken = default);
}
