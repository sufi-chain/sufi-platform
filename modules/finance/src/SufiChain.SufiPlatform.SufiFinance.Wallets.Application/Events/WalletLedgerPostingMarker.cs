using SufiChain.SufiPlatform.SufiFinance.Accounting;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public sealed class WalletLedgerPostingMarker : IWalletLedgerPostingMarker, ITransientDependency
{
    private readonly IWalletRepository _wallets;
    private readonly IAccountingPostingRuleLookup _rules;

    public WalletLedgerPostingMarker(IWalletRepository wallets, IAccountingPostingRuleLookup rules)
    {
        _wallets = wallets;
        _rules = rules;
    }

    public async Task MarkPaymentPostingPendingWhenRuleMissingAsync(
        Guid paymentRequestId,
        CancellationToken cancellationToken = default)
    {
        if (paymentRequestId == Guid.Empty)
        {
            return;
        }

        if (await _rules.HasActiveRuleAsync(AccountingPostingRuleKeys.PaymentCompleted, cancellationToken))
        {
            return;
        }

        var idempotencyKey = $"payment:{paymentRequestId}:complete";
        var wallet = await _wallets.FindByIdempotencyKeyAsync(idempotencyKey, includeDetails: true, cancellationToken);
        if (wallet == null || !wallet.TryMarkEntryPostingPending(idempotencyKey))
        {
            return;
        }

        await _wallets.UpdateAsync(wallet, autoSave: true, cancellationToken);
    }
}
