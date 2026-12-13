using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.ETOs;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public static class AccountingPostingRuleKeys
{
    public const string InvoiceCreated = "INVOICE_CREATED";
    public const string InvoicePaid = "INVOICE_PAID";
    public const string PaymentCompleted = "PAYMENT_COMPLETED";
    public const string PaymentRefunded = "PAYMENT_REFUNDED";
    public const string WalletCredited = "WALLET_CREDITED";
    public const string WalletDebited = "WALLET_DEBITED";
}

public abstract class AccountingIntegrationEventHandler
{
    private readonly IEventInboxStore _inbox;
    private readonly ICurrentTenant _currentTenant;
    private readonly IAccountingPostingOrchestrator _orchestrator;
    private readonly IClock _clock;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ILogger _logger;
    private readonly IServiceProvider _serviceProvider;

    private const int MaximumAttempts = 5;

    protected AccountingIntegrationEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
    {
        _inbox = inbox;
        _currentTenant = currentTenant;
        _orchestrator = orchestrator;
        _clock = clock;
        _unitOfWorkManager = unitOfWorkManager;
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected async Task PostAsync(
        SufiIntegrationEto eventData,
        string handlerKey,
        AccountingPostingRequest request)
    {
        if (eventData.Id == Guid.Empty)
        {
            throw new ArgumentException(
                "Financial integration events must have a non-empty event id.",
                nameof(eventData));
        }

        var claimed = false;
        try
        {
            using (_currentTenant.Change(eventData.TenantId))
            {
                using var claimUow = _unitOfWorkManager.Begin(
                    requiresNew: true,
                    isTransactional: true);

                if (!await _inbox.TryBeginAsync(
                        eventData.Id,
                        eventData.TenantId,
                        consumer: handlerKey,
                        correlationId: eventData.CorrelationId,
                        causationId: eventData.CausationId))
                {
                    var existing = await _inbox.FindAsync(
                        eventData.Id,
                        eventData.TenantId,
                        handlerKey);

                    if (existing?.Status is EventProcessingStatus.Processed or
                        EventProcessingStatus.DeadLettered)
                    {
                        await claimUow.CompleteAsync();
                        return;
                    }

                    throw new InvalidOperationException(
                        $"Finance event {eventData.Id} is already being processed or is scheduled for retry.");
                }

                claimed = true;
                await claimUow.CompleteAsync();
            }

            using (_currentTenant.Change(eventData.TenantId))
            {
                using var processingUow = _unitOfWorkManager.Begin(
                    requiresNew: true,
                    isTransactional: true);

                await _orchestrator.PostAsync(request);

                await _inbox.MarkProcessedAsync(
                    eventData.Id,
                    eventData.TenantId,
                    handlerKey);
                await processingUow.CompleteAsync();
            }
        }
        catch (Exception exception) when (claimed && IsMissingPostingRule(exception))
        {
            _logger.LogWarning(
                exception,
                "Skipped accounting posting for {RuleKey} on {SourceType} {SourceId} because the posting rule is missing. The ledger entry stays posting-pending.",
                request.RuleKey,
                request.SourceType,
                request.SourceId);

            using (_currentTenant.Change(eventData.TenantId))
            {
                using var skipUow = _unitOfWorkManager.Begin(
                    requiresNew: true,
                    isTransactional: true);
                if (TryReadPaymentRequestId(request, out var paymentRequestId))
                {
                    var marker = _serviceProvider.GetService<IWalletLedgerPostingMarker>();
                    if (marker != null)
                    {
                        await marker.MarkPaymentPostingPendingWhenRuleMissingAsync(paymentRequestId);
                    }
                }

                await _inbox.MarkProcessedAsync(
                    eventData.Id,
                    eventData.TenantId,
                    handlerKey);
                await skipUow.CompleteAsync();
            }
        }
        catch (Exception exception) when (claimed)
        {
            using (_currentTenant.Change(eventData.TenantId))
            {
                using var failureUow = _unitOfWorkManager.Begin(
                    requiresNew: true,
                    isTransactional: true);

                var receipt = await _inbox.FindAsync(
                    eventData.Id,
                    eventData.TenantId,
                    handlerKey);

                if (receipt is not null && receipt.AttemptCount >= MaximumAttempts)
                {
                    await _inbox.MarkDeadLetteredAsync(
                        eventData.Id,
                        eventData.TenantId,
                        handlerKey,
                        exception.ToString());
                }
                else
                {
                    await _inbox.MarkRetryAsync(
                        eventData.Id,
                        eventData.TenantId,
                        handlerKey,
                        _clock.Now.AddMinutes(1),
                        exception.ToString());
                }

                await failureUow.CompleteAsync();
            }

            throw;
        }
    }

    private static bool IsMissingPostingRule(Exception exception) =>
        exception is BusinessException business &&
        business.Code == SufiFinanceErrorCodes.AccountingPostingRuleNotFound;

    private static bool TryReadPaymentRequestId(AccountingPostingRequest request, out Guid paymentRequestId)
    {
        paymentRequestId = Guid.Empty;
        const string suffix = ":completed";
        if (!string.Equals(request.SourceType, "Payment", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrEmpty(request.SourceId) ||
            !request.SourceId.EndsWith(suffix, StringComparison.Ordinal))
        {
            return false;
        }

        return Guid.TryParse(request.SourceId[..^suffix.Length], out paymentRequestId);
    }
}

public sealed class InvoiceCreatedAccountingEventHandler :
    AccountingIntegrationEventHandler,
    IDistributedEventHandler<InvoiceCreatedEto>,
    ITransientDependency
{
    public InvoiceCreatedAccountingEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
        : base(inbox, currentTenant, orchestrator, clock, unitOfWorkManager, logger, serviceProvider)
    {
    }

    public Task HandleEventAsync(InvoiceCreatedEto eventData) =>
        PostAsync(
            eventData,
            nameof(InvoiceCreatedAccountingEventHandler),
            new AccountingPostingRequest(
                AccountingPostingRuleKeys.InvoiceCreated,
                "Invoice",
                $"{eventData.InvoiceId}:created",
                eventData.Id,
                eventData.TotalAmount,
                eventData.CurrencyCode,
                eventData.OccurredAt,
                $"Invoice {eventData.InvoiceNumber} created"));
}

public sealed class InvoicePaidAccountingEventHandler :
    AccountingIntegrationEventHandler,
    IDistributedEventHandler<InvoicePaidEto>,
    ITransientDependency
{
    public InvoicePaidAccountingEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
        : base(inbox, currentTenant, orchestrator, clock, unitOfWorkManager, logger, serviceProvider)
    {
    }

    public Task HandleEventAsync(InvoicePaidEto eventData) =>
        PostAsync(
            eventData,
            nameof(InvoicePaidAccountingEventHandler),
            new AccountingPostingRequest(
                AccountingPostingRuleKeys.InvoicePaid,
                "Invoice",
                $"{eventData.InvoiceId}:paid",
                eventData.Id,
                eventData.PaidAmount,
                eventData.CurrencyCode,
                eventData.OccurredAt,
                $"Invoice {eventData.InvoiceId} paid"));
}

public sealed class PaymentCompletedAccountingEventHandler :
    AccountingIntegrationEventHandler,
    IDistributedEventHandler<PaymentCompletedEto>,
    ITransientDependency
{
    public PaymentCompletedAccountingEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
        : base(inbox, currentTenant, orchestrator, clock, unitOfWorkManager, logger, serviceProvider)
    {
    }

    public Task HandleEventAsync(PaymentCompletedEto eventData) =>
        PostAsync(
            eventData,
            nameof(PaymentCompletedAccountingEventHandler),
            new AccountingPostingRequest(
                AccountingPostingRuleKeys.PaymentCompleted,
                "Payment",
                $"{eventData.PaymentRequestId}:completed",
                eventData.Id,
                eventData.Amount,
                eventData.CurrencyCode,
                eventData.OccurredAt,
                $"Payment {eventData.TrackingNumber} completed"));
}

public sealed class PaymentRefundedAccountingEventHandler :
    AccountingIntegrationEventHandler,
    IDistributedEventHandler<PaymentRefundedEto>,
    ITransientDependency
{
    public PaymentRefundedAccountingEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
        : base(inbox, currentTenant, orchestrator, clock, unitOfWorkManager, logger, serviceProvider)
    {
    }

    public Task HandleEventAsync(PaymentRefundedEto eventData) =>
        PostAsync(
            eventData,
            nameof(PaymentRefundedAccountingEventHandler),
            new AccountingPostingRequest(
                AccountingPostingRuleKeys.PaymentRefunded,
                "Payment",
                $"{eventData.PaymentRequestId}:refunded",
                eventData.Id,
                eventData.RefundedAmount,
                eventData.CurrencyCode,
                eventData.OccurredAt,
                $"Payment {eventData.TrackingNumber} refunded"));
}

public sealed class WalletCreditedAccountingEventHandler :
    AccountingIntegrationEventHandler,
    IDistributedEventHandler<WalletCreditedEto>,
    ITransientDependency
{
    public WalletCreditedAccountingEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
        : base(inbox, currentTenant, orchestrator, clock, unitOfWorkManager, logger, serviceProvider)
    {
    }

    public Task HandleEventAsync(WalletCreditedEto eventData) =>
        PostAsync(
            eventData,
            nameof(WalletCreditedAccountingEventHandler),
            new AccountingPostingRequest(
                AccountingPostingRuleKeys.WalletCredited,
                "WalletEntry",
                eventData.EntryId.ToString(),
                eventData.Id,
                eventData.Amount,
                eventData.CurrencyCode,
                eventData.OccurredAt,
                $"Wallet {eventData.WalletId} credited"));
}

public sealed class WalletDebitedAccountingEventHandler :
    AccountingIntegrationEventHandler,
    IDistributedEventHandler<WalletDebitedEto>,
    ITransientDependency
{
    public WalletDebitedAccountingEventHandler(
        IEventInboxStore inbox,
        ICurrentTenant currentTenant,
        IAccountingPostingOrchestrator orchestrator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<AccountingIntegrationEventHandler> logger,
        IServiceProvider serviceProvider)
        : base(inbox, currentTenant, orchestrator, clock, unitOfWorkManager, logger, serviceProvider)
    {
    }

    public Task HandleEventAsync(WalletDebitedEto eventData) =>
        PostAsync(
            eventData,
            nameof(WalletDebitedAccountingEventHandler),
            new AccountingPostingRequest(
                AccountingPostingRuleKeys.WalletDebited,
                "WalletEntry",
                eventData.EntryId.ToString(),
                eventData.Id,
                eventData.Amount,
                eventData.CurrencyCode,
                eventData.OccurredAt,
                $"Wallet {eventData.WalletId} debited"));
}
