using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class PaymentCompletedInvoiceEventHandler :
    IDistributedEventHandler<PaymentCompletedEto>, ITransientDependency
{
    private readonly IInvoiceRepository _repository;
    private readonly IDistributedEventIdempotencyStore _idempotency;
    private readonly ICurrentTenant _currentTenant;
    private readonly IGuidGenerator _guids;
    private readonly OrphanedInvoicePaymentHandler _orphans;

    public PaymentCompletedInvoiceEventHandler(IInvoiceRepository repository,
        IDistributedEventIdempotencyStore idempotency, ICurrentTenant currentTenant, IGuidGenerator guids,
        OrphanedInvoicePaymentHandler orphans)
    {
        _repository = repository;
        _idempotency = idempotency;
        _currentTenant = currentTenant;
        _guids = guids;
        _orphans = orphans;
    }

    public virtual async Task HandleEventAsync(PaymentCompletedEto eventData)
    {
        if (!IsInvoiceEvent(eventData.LinkedEntityType, eventData.LinkedEntityId)) return;
        if (eventData.Id != Guid.Empty && !await _idempotency.TryBeginAsync(eventData.Id, eventData.TenantId)) return;
        using (_currentTenant.Change(eventData.TenantId))
        {
            var invoice = await _repository.FindByPaymentRequestIdAsync(eventData.PaymentRequestId);
            if (invoice == null || invoice.Id != eventData.LinkedEntityId) return;
            if ((invoice.Status is InvoiceStatus.Cancelled or InvoiceStatus.Expired) &&
                await _orphans.TryHandleAsync(invoice, eventData))
            {
                await _repository.UpdateAsync(invoice, autoSave: true);
                return;
            }

            invoice.CompleteGatewayPayment(eventData.PaymentRequestId, eventData.Amount, eventData.CurrencyCode,
                eventData.OccurredAt, _guids.Create());
            await _repository.UpdateAsync(invoice, autoSave: true);
        }
    }

    private static bool IsInvoiceEvent(string? type, Guid? id) =>
        id.HasValue && string.Equals(type, "Invoice", StringComparison.OrdinalIgnoreCase);
}

public class PaymentFailedInvoiceEventHandler :
    IDistributedEventHandler<PaymentFailedEto>,
    ILocalEventHandler<PaymentFailedEto>,
    ITransientDependency
{
    private readonly IInvoiceRepository _repository;
    private readonly ICurrentTenant _currentTenant;

    public PaymentFailedInvoiceEventHandler(IInvoiceRepository repository, ICurrentTenant currentTenant)
    {
        _repository = repository;
        _currentTenant = currentTenant;
    }

    public virtual async Task HandleEventAsync(PaymentFailedEto eventData)
    {
        if (!eventData.LinkedEntityId.HasValue ||
            !string.Equals(eventData.LinkedEntityType, "Invoice", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        using (_currentTenant.Change(eventData.TenantId))
        {
            var invoice = await _repository.FindByPaymentRequestIdAsync(eventData.PaymentRequestId);
            if (invoice == null || invoice.Id != eventData.LinkedEntityId)
            {
                return;
            }

            // FailGatewayPayment is the once-only guard. A cache claim must not
            // skip a later delivery while the invoice is still waiting for payment.
            if (invoice.Status != InvoiceStatus.WaitingForPayment ||
                invoice.PaymentRequestId != eventData.PaymentRequestId)
            {
                return;
            }

            invoice.FailGatewayPayment(eventData.PaymentRequestId, eventData.FailureReason);
            await _repository.UpdateAsync(invoice, autoSave: true);
        }
    }
}
