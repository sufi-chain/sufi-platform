namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Server-side verify that does not need the payer's callback query string.
/// ZarinPal code 101 (already verified) is a success.
/// </summary>
public interface IPaymentServerReverify
{
    Task<PaymentVerifyResult> VerifyWithoutCallbackAsync(
        PaymentCallbackContext context,
        CancellationToken cancellationToken = default);
}

public interface IZarinPalRecoveryGateway
{
    long ToRials(decimal amount, string currencyCode);

    Task<ZarinPalUnverifiedInquiry> ListUnverifiedAsync(
        GatewayEnvironment environment,
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken = default);

    Task<ZarinPalReportPull> ListTransactionsAsync(
        GatewayEnvironment environment,
        IReadOnlyDictionary<string, string> parameters,
        DateTimeOffset fromInclusive,
        DateTimeOffset toExclusive,
        int pageSize,
        int maxPages,
        CancellationToken cancellationToken = default);
}

public sealed record ZarinPalUnverifiedAuthority(string Authority, long AmountRials);

public sealed record ZarinPalUnverifiedInquiry(
    bool Succeeded,
    int Code,
    IReadOnlyList<ZarinPalUnverifiedAuthority> Authorities);

public sealed record ZarinPalReportTransaction(
    string? Authority,
    string? ReferenceId,
    long AmountRials,
    ZarinPalReportRowKind Kind,
    DateTimeOffset? CreatedAt);

public sealed record ZarinPalReportPull(
    bool Available,
    string? UnavailableReason,
    IReadOnlyList<ZarinPalReportTransaction> Transactions);
