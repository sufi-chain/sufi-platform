namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Host-scoped AI Credit account for one tenant.
/// A repeated source key is the same movement. Included credits are spent before purchased credits.
/// </summary>
public interface IAiCreditLedgerAccount
{
    Task<AiCreditLedger> EnsureAsync(Guid subjectTenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Host callers pass a null <paramref name="callerTenantId"/> and may read any tenant.
    /// A tenant caller may read only that tenant.
    /// </summary>
    Task<AiCreditBalance> GetBalanceAsync(
        Guid subjectTenantId,
        Guid? callerTenantId,
        CancellationToken cancellationToken = default);

    Task<bool> HasEntryAsync(
        Guid subjectTenantId,
        string sourceKey,
        CancellationToken cancellationToken = default);

    Task<AiCreditLedgerEntry> GrantIncludedAsync(
        Guid subjectTenantId,
        decimal amount,
        string sourceKey,
        Guid? planId = null,
        DateTime? periodStart = null,
        DateTime? periodEnd = null,
        CancellationToken cancellationToken = default);

    Task<AiCreditLedgerEntry> TopUpPurchasedAsync(
        Guid subjectTenantId,
        decimal amount,
        string sourceKey,
        CancellationToken cancellationToken = default);

    Task<AiCreditLedgerEntry> DebitUsageAsync(
        Guid subjectTenantId,
        decimal amount,
        string sourceKey,
        CancellationToken cancellationToken = default);

    Task<AiCreditLedgerEntry> ExpireIncludedAsync(
        Guid subjectTenantId,
        string sourceKey,
        DateTime? periodStart = null,
        DateTime? periodEnd = null,
        CancellationToken cancellationToken = default);
}
