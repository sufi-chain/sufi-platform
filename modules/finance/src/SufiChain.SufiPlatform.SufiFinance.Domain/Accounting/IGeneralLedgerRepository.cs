namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Query port for the authoritative, posted General Ledger read model.
/// </summary>
public interface IGeneralLedgerRepository
{
    Task<List<GeneralLedgerAccountBalance>> GetAccountBalancesAsync(
        GeneralLedgerQuery query,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default);

    Task<long> GetAccountBalanceCountAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken = default);

    Task<GeneralLedgerTotals> GetTotalsAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken = default);

    Task<List<GeneralLedgerLine>> GetLinesAsync(
        GeneralLedgerQuery query,
        int skipCount,
        int maxResultCount,
        string sorting,
        CancellationToken cancellationToken = default);

    Task<long> GetLineCountAsync(
        GeneralLedgerQuery query,
        CancellationToken cancellationToken = default);
}
