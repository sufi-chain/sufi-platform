namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Optional provider report used by daily reconciliation.
/// Providers without a report API still reconcile through CSV upload.
/// </summary>
public interface IPaymentReportGateway
{
    Task<PaymentReportPull> ListTransactionsAsync(
        GatewayEnvironment environment,
        IReadOnlyDictionary<string, string> parameters,
        DateTimeOffset fromInclusive,
        DateTimeOffset toExclusive,
        int pageSize,
        int maxPages,
        CancellationToken cancellationToken = default);
}

public sealed record PaymentReportTransaction(
    string? GatewayReference,
    string? ProviderReference,
    decimal Amount,
    string? CurrencyCode,
    PaymentReportRowKind Kind,
    DateTimeOffset? CreatedAt);

public sealed record PaymentReportPull(
    bool Available,
    string? UnavailableReason,
    IReadOnlyList<PaymentReportTransaction> Transactions);
