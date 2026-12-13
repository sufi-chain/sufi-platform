using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using Volo.Abp;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoiceFxRepricer : IInvoiceFxRepricer
{
    private readonly IExchangeRateLookup _rates;
    private readonly IClock _clock;
    private readonly HostBilledInvoiceFxOptions _hostBilling;

    public InvoiceFxRepricer(
        IExchangeRateLookup rates,
        IClock clock,
        IOptions<HostBilledInvoiceFxOptions>? hostBilling = null)
    {
        _rates = rates;
        _clock = clock;
        _hostBilling = hostBilling?.Value ?? new HostBilledInvoiceFxOptions();
    }

    public virtual async Task RepricePendingAsync(Invoice invoice, CancellationToken cancellationToken = default)
    {
        if (invoice.Status != InvoiceStatus.Pending)
        {
            return;
        }

        var pairs = invoice.LineItems
            .Where(line => line.NeedsFx(invoice.CurrencyCode))
            .Select(line => (From: line.OriginalCurrencyCode!, To: invoice.CurrencyCode))
            .Distinct()
            .ToList();
        if (pairs.Count == 0)
        {
            return;
        }

        var rates = new Dictionary<(string From, string To), decimal>(pairs.Count);
        foreach (var pair in pairs)
        {
            rates[pair] = await ResolveRateAsync(invoice, pair.From, pair.To, cancellationToken);
        }

        invoice.RepriceFxLines((from, to) => rates[(from, to)]);
    }

    protected virtual async Task<decimal> ResolveRateAsync(
        Invoice invoice,
        string fromCurrency,
        string toCurrency,
        CancellationToken cancellationToken)
    {
        var from = fromCurrency.Trim().ToUpperInvariant();
        var to = toCurrency.Trim().ToUpperInvariant();
        var now = _clock.Now;
        var hostBilled = IsHostBilled(invoice);

        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            return 1m;
        }

        var direct = await FindRateAsync(from, to, now, hostBilled, cancellationToken);
        if (direct.HasValue)
        {
            return direct.Value;
        }

        // USD → IRR via IRT × 10 when only a USD→IRT manual quote exists.
        if (string.Equals(to, SufiFinanceCurrencyCodes.Irr, StringComparison.Ordinal) &&
            !string.Equals(from, SufiFinanceCurrencyCodes.Irt, StringComparison.Ordinal))
        {
            var viaIrt = await FindRateAsync(from, SufiFinanceCurrencyCodes.Irt, now, hostBilled, cancellationToken);
            if (viaIrt.HasValue)
            {
                return viaIrt.Value * 10m;
            }
        }

        var code = hostBilled && !string.IsNullOrWhiteSpace(_hostBilling.MissingRateErrorCode)
            ? _hostBilling.MissingRateErrorCode
            : SufiFinanceInvoicingErrorCodes.FxRateUnavailable;
        throw new BusinessException(code)
            .WithData("FromCurrency", from)
            .WithData("ToCurrency", to)
            .WithData("CurrencyCode", to);
    }

    private bool IsHostBilled(Invoice invoice)
    {
        var reference = invoice.ExternalReference;
        if (string.IsNullOrEmpty(reference))
        {
            return false;
        }

        return _hostBilling.ExternalReferencePrefixes.Any(prefix =>
            !string.IsNullOrEmpty(prefix) &&
            reference.StartsWith(prefix, StringComparison.Ordinal));
    }

    private Task<decimal?> FindRateAsync(
        string from,
        string to,
        DateTime asOf,
        bool hostBilled,
        CancellationToken cancellationToken) =>
        hostBilled
            ? _rates.FindHostManualUsableRateAsync(from, to, asOf, cancellationToken)
            : _rates.FindManualUsableRateAsync(from, to, asOf, cancellationToken);
}
