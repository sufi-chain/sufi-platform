namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Marks a payment wallet ledger entry when accounting cannot post it yet.
/// The idempotency key <c>payment:{paymentRequestId}:complete</c> is unchanged.
/// </summary>
public interface IWalletLedgerPostingMarker
{
    Task MarkPaymentPostingPendingWhenRuleMissingAsync(
        Guid paymentRequestId,
        CancellationToken cancellationToken = default);
}
