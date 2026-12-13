using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class PaymentCompletedWalletEventHandler :
    IDistributedEventHandler<PaymentCompletedEto>, ITransientDependency
{
    private readonly IWalletFundsIntegrationService _funds;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IWalletLedgerPostingMarker _postingMarker;

    public PaymentCompletedWalletEventHandler(
        IWalletFundsIntegrationService funds,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        IWalletLedgerPostingMarker postingMarker)
    {
        _funds = funds;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _postingMarker = postingMarker;
    }

    public virtual Task HandleEventAsync(PaymentCompletedEto eventData)
    {
        if (!string.Equals(eventData.LinkedEntityType, "WalletTopUp", StringComparison.OrdinalIgnoreCase)
            || !eventData.PayerUserId.HasValue)
        {
            return Task.CompletedTask;
        }

        return WalletTopUpUnitOfWork.RunAsync(_unitOfWorkManager, _currentTenant, eventData.TenantId, async () =>
        {
            await _funds.CreditAsync(new WalletOperationDto
            {
                OwnerType = "User",
                OwnerId = eventData.PayerUserId.Value.ToString(),
                CurrencyCode = eventData.CurrencyCode,
                Amount = eventData.Amount,
                IdempotencyKey = $"payment:{eventData.PaymentRequestId}:complete",
                SourceType = "Payment",
                SourceId = eventData.PaymentRequestId.ToString(),
                Description = $"Payment top-up {eventData.TrackingNumber}"
            });
            await _postingMarker.MarkPaymentPostingPendingWhenRuleMissingAsync(eventData.PaymentRequestId);
        });
    }
}

public class PaymentRefundedWalletEventHandler :
    IDistributedEventHandler<PaymentRefundedEto>, ITransientDependency
{
    private readonly IWalletFundsIntegrationService _funds;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public PaymentRefundedWalletEventHandler(
        IWalletFundsIntegrationService funds,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _funds = funds;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual Task HandleEventAsync(PaymentRefundedEto eventData)
    {
        if (!string.Equals(eventData.LinkedEntityType, "WalletTopUp", StringComparison.OrdinalIgnoreCase)
            || !eventData.PayerUserId.HasValue)
        {
            return Task.CompletedTask;
        }

        return WalletTopUpUnitOfWork.RunAsync(_unitOfWorkManager, _currentTenant, eventData.TenantId, () =>
            _funds.DebitAsync(new WalletOperationDto
            {
                OwnerType = "User",
                OwnerId = eventData.PayerUserId.Value.ToString(),
                CurrencyCode = eventData.CurrencyCode,
                Amount = eventData.RefundedAmount,
                IdempotencyKey = $"payment:{eventData.PaymentRequestId}:refund",
                SourceType = "Refund",
                SourceId = eventData.PaymentRequestId.ToString(),
                Description = "Payment top-up refund"
            }));
    }
}

/// <summary>
/// Commits a wallet top-up on its own unit of work. The inbox unit of work runs
/// every payment handler and rolls back when one throws. A missing accounting
/// posting rule is not one of those failures. A cache claim taken before a
/// rollback made the retry skip the credit. The ledger idempotency key commits
/// with the balance, so a second delivery does not credit again.
/// </summary>
internal static class WalletTopUpUnitOfWork
{
    public static async Task RunAsync(
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        Guid? tenantId,
        Func<Task> action)
    {
        using (currentTenant.Change(tenantId))
        {
            try
            {
                using var unitOfWork = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                await action();
                await unitOfWork.CompleteAsync();
                return;
            }
            catch (Exception exception) when (IsSingleConnectionNestedTransaction(exception))
            {
                // SQLite tests share one connection, which cannot open the second
                // transaction. The ambient unit of work is the payment unit of
                // work there, and it commits together with this credit.
            }

            await action();
        }
    }

    private static bool IsSingleConnectionNestedTransaction(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is InvalidOperationException &&
                current.Message.Contains("nested transactions", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
