namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

/// <summary>
/// Cross-submodule rate lookup for invoicing FX freeze. Lives in Application.Contracts
/// so Invoicing.Application does not reference ExchangeRates.Domain.
/// </summary>
public interface IExchangeRateLookup
{
    /// <summary>
    /// Best manual rate that is still usable at <paramref name="asOf"/> for a tenant's own invoices.
    /// Prefers the host setting, then a host row, then the current tenant's row.
    /// </summary>
    Task<decimal?> FindManualUsableRateAsync(
        string fromCurrency,
        string toCurrency,
        DateTime asOf,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Host setting, then a host manual row, both read under <c>CurrentTenant.Change(null)</c>.
    /// A tenant row is never returned. Null when neither host source exists.
    /// </summary>
    Task<decimal?> FindHostManualUsableRateAsync(
        string fromCurrency,
        string toCurrency,
        DateTime asOf,
        CancellationToken cancellationToken = default);
}
