using System.Globalization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Payments;

/// <summary>
/// Marks a HelpDesk ticket from Finance payment events when the invoice external
/// reference is <c>HelpDesk:Ticket:{ticketId}</c>. Full payment only. A partial
/// amount does nothing. A full refund of that same invoice appends history.
/// The receipt row commits in the same transaction as the ticket update.
/// The feature <see cref="HelpDeskFeatures.Names.TicketingInvoicePayment"/> defaults off.
/// Turning it on does not scan tickets. A deferred paid or refund is applied only when a
/// later delivery correlates to that invoice, reference, and payment.
/// </summary>
public class HelpDeskTicketInvoicePaymentHandler :
    IDistributedEventHandler<InvoicePaidEto>,
    IDistributedEventHandler<PaymentCompletedEto>,
    IDistributedEventHandler<PaymentRefundedEto>,
    ITransientDependency
{
    public const string IdempotencyHandlerKey = TicketFinanceEventReceipt.ConsumerName;

    private const int CommitAttempts = 8;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(40);

    private readonly ITicketRepository _tickets;
    private readonly IRepository<TicketFinanceEventReceipt, Guid> _receipts;
    private readonly IInvoiceIntegrationService _invoices;
    private readonly ICurrentTenant _currentTenant;
    private readonly IFeatureChecker _features;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guids;
    private readonly ILogger<HelpDeskTicketInvoicePaymentHandler> _logger;

    public HelpDeskTicketInvoicePaymentHandler(
        ITicketRepository tickets,
        IRepository<TicketFinanceEventReceipt, Guid> receipts,
        IInvoiceIntegrationService invoices,
        ICurrentTenant currentTenant,
        IFeatureChecker features,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guids,
        ILogger<HelpDeskTicketInvoicePaymentHandler> logger)
    {
        _tickets = tickets;
        _receipts = receipts;
        _invoices = invoices;
        _currentTenant = currentTenant;
        _features = features;
        _unitOfWorkManager = unitOfWorkManager;
        _guids = guids;
        _logger = logger;
    }

    public virtual async Task HandleEventAsync(InvoicePaidEto eventData)
    {
        if (!HelpDeskTicketInvoiceReference.TryParse(eventData.ExternalReference, out var ticketId))
        {
            return;
        }

        await MarkPaidAsync(
            eventData.Id,
            eventData.TenantId,
            ticketId,
            eventData.ExternalReference!,
            eventData.InvoiceId,
            eventData.PaymentRequestId,
            eventData.PaidAmount,
            eventData.CurrencyCode,
            eventData.OccurredAt);
    }

    public virtual async Task HandleEventAsync(PaymentCompletedEto eventData)
    {
        if (!IsTicketLink(eventData.LinkedEntityType, eventData.LinkedEntityId, out var ticketId))
        {
            return;
        }

        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        await MarkPaidAsync(
            eventData.Id,
            eventData.TenantId,
            ticketId,
            reference,
            invoiceId: null,
            eventData.PaymentRequestId,
            eventData.Amount,
            eventData.CurrencyCode,
            eventData.OccurredAt);
    }

    public virtual async Task HandleEventAsync(PaymentRefundedEto eventData)
    {
        if (eventData.Id == Guid.Empty ||
            !IsInvoiceLink(eventData.LinkedEntityType, eventData.LinkedEntityId, out var invoiceId))
        {
            _logger.LogInformation(
                "Ignoring refund {PaymentRequestId} because it is not linked to an invoice. Type={LinkedEntityType}, Tenant={TenantId}.",
                eventData.PaymentRequestId,
                eventData.LinkedEntityType,
                eventData.TenantId);
            return;
        }

        using (_currentTenant.Change(eventData.TenantId))
        {
            var enabled = await IsEnabledAsync(invoiceId, eventData.TenantId);
            var invoice = await _invoices.GetByIdAsync(invoiceId);
            if (!TryReadRefund(invoice, eventData, out var ticketId, out var reference))
            {
                return;
            }

            for (var attempt = 1; attempt <= CommitAttempts; attempt++)
            {
                var outcome = await InTransactionAsync(() =>
                    ApplyRefundOnceAsync(eventData, invoice!, ticketId, reference, enabled));
                if (outcome != ApplyOutcome.NotReady)
                {
                    return;
                }

                if (attempt < CommitAttempts)
                {
                    await Task.Delay(RetryDelay);
                }
            }
        }

        throw new AbpDbConcurrencyException(
            $"Ticket refund {eventData.Id} waited for the paid marker and did not commit.");
    }

    private async Task MarkPaidAsync(
        Guid eventId,
        Guid? tenantId,
        Guid ticketId,
        string externalReference,
        Guid? invoiceId,
        Guid? paymentRequestId,
        decimal paidAmount,
        string currencyCode,
        DateTime occurredAt)
    {
        if (eventId == Guid.Empty)
        {
            return;
        }

        using (_currentTenant.Change(tenantId))
        {
            var enabled = await IsEnabledAsync(ticketId, tenantId);
            var invoice = await _invoices.GetByExternalReferenceAsync(externalReference);
            if (!IsFullPayment(invoice, invoiceId, paymentRequestId, paidAmount, currencyCode))
            {
                _logger.LogInformation(
                    "Invoice {ExternalReference} is not a full match for ticket {TicketId}. Tenant={TenantId}.",
                    externalReference,
                    ticketId,
                    tenantId);
                return;
            }

            for (var attempt = 1; attempt <= CommitAttempts; attempt++)
            {
                var outcome = await InTransactionAsync(() =>
                    ApplyPaidOnceAsync(eventId, ticketId, invoice!, paidAmount, occurredAt, enabled));
                if (outcome != ApplyOutcome.NotReady)
                {
                    return;
                }

                if (attempt < CommitAttempts)
                {
                    await Task.Delay(RetryDelay);
                }
            }
        }

        throw new AbpDbConcurrencyException(
            $"Ticket payment {eventId} did not commit for ticket {ticketId}.");
    }

    private async Task<ApplyOutcome> ApplyPaidOnceAsync(
        Guid eventId,
        Guid ticketId,
        InvoiceByExternalReferenceDto invoice,
        decimal paidAmount,
        DateTime occurredAt,
        bool enabled)
    {
        if (await ReceiptExistsAsync(eventId))
        {
            return ApplyOutcome.Duplicate;
        }

        var ticket = await _tickets.FindAsync(ticketId, includeDetails: true);
        if (ticket is null)
        {
            _logger.LogInformation(
                "Ticket {TicketId} was not found in tenant {TenantId}. Invoice {InvoiceId} was not applied.",
                ticketId,
                _currentTenant.Id,
                invoice.InvoiceId);
            return ApplyOutcome.Missing;
        }

        if (!enabled)
        {
            if (!ticket.TryDeferInvoicePaid(
                    eventId,
                    invoice.InvoiceId,
                    invoice.ExternalReference,
                    paidAmount,
                    invoice.CurrencyCode,
                    occurredAt,
                    invoice.PaymentRequestId))
            {
                return ApplyOutcome.Unchanged;
            }

            await _tickets.UpdateAsync(ticket, autoSave: true);
            return ApplyOutcome.Deferred;
        }

        var correlatedDeferredPaid = ticket.ReadCorrelatedDeferredPaidEventId(
            invoice.InvoiceId,
            invoice.ExternalReference,
            invoice.CurrencyCode,
            invoice.PaymentRequestId);
        var marked = ticket.TryMarkInvoicePaid(
            invoice.InvoiceId,
            invoice.ExternalReference,
            paidAmount,
            invoice.CurrencyCode,
            occurredAt,
            invoice.PaymentRequestId);
        var appliedRefunds = ticket.ApplyCorrelatedDeferredRefunds();
        var equivalent = !marked && ticket.MatchesRecordedInvoicePayment(
            invoice.InvoiceId,
            invoice.ExternalReference,
            invoice.CurrencyCode,
            invoice.PaymentRequestId);
        if (!marked && !equivalent && appliedRefunds.Count == 0)
        {
            return ApplyOutcome.Unchanged;
        }

        if (equivalent)
        {
            ticket.DiscardCorrelatedDeferredPaid(
                invoice.InvoiceId,
                invoice.ExternalReference,
                invoice.CurrencyCode,
                invoice.PaymentRequestId);
        }

        if (marked || appliedRefunds.Count > 0 || (equivalent && correlatedDeferredPaid is not null))
        {
            await _tickets.UpdateAsync(ticket, autoSave: true);
        }

        if (marked || equivalent)
        {
            await InsertReceiptAsync(eventId);
            if (correlatedDeferredPaid is Guid previousPaid &&
                previousPaid != eventId &&
                !await ReceiptExistsAsync(previousPaid))
            {
                await InsertReceiptAsync(previousPaid);
            }
        }

        foreach (var refundEventId in appliedRefunds)
        {
            await InsertReceiptAsync(refundEventId);
        }

        return ApplyOutcome.Applied;
    }

    private async Task<ApplyOutcome> ApplyRefundOnceAsync(
        PaymentRefundedEto eventData,
        InvoiceByExternalReferenceDto invoice,
        Guid ticketId,
        string reference,
        bool enabled)
    {
        if (await ReceiptExistsAsync(eventData.Id))
        {
            return ApplyOutcome.Duplicate;
        }

        var ticket = await _tickets.FindAsync(ticketId, includeDetails: true);
        if (ticket is null)
        {
            _logger.LogInformation(
                "Ticket {TicketId} was not found in tenant {TenantId}. Refund {PaymentRequestId} was not applied.",
                ticketId,
                eventData.TenantId,
                eventData.PaymentRequestId);
            return ApplyOutcome.Missing;
        }

        if (!enabled)
        {
            if (!ticket.TryDeferInvoiceRefund(
                    eventData.Id,
                    invoice.InvoiceId,
                    reference,
                    eventData.PaymentRequestId,
                    invoice.CurrencyCode,
                    eventData.RefundedAmount,
                    eventData.OccurredAt))
            {
                return ApplyOutcome.Unchanged;
            }

            await _tickets.UpdateAsync(ticket, autoSave: true);
            return ApplyOutcome.Deferred;
        }

        var deferredPaidEventId = ticket.ReadDeferredPaidEventId();
        var appliedDeferredPaid = ticket.TryApplyDeferredInvoicePaid(
            invoice.InvoiceId,
            reference,
            invoice.CurrencyCode,
            invoice.PaymentRequestId);
        if (!string.Equals(ticket.ReadPaymentState(), TicketPaymentStates.Paid, StringComparison.Ordinal))
        {
            if (!ticket.TryDeferInvoiceRefund(
                    eventData.Id,
                    invoice.InvoiceId,
                    reference,
                    eventData.PaymentRequestId,
                    invoice.CurrencyCode,
                    eventData.RefundedAmount,
                    eventData.OccurredAt))
            {
                return ApplyOutcome.Unchanged;
            }

            await _tickets.UpdateAsync(ticket, autoSave: true);
            return ApplyOutcome.Deferred;
        }

        var markedRefund = ticket.TryMarkInvoiceRefunded(
            invoice.InvoiceId,
            reference,
            eventData.PaymentRequestId,
            invoice.CurrencyCode,
            eventData.RefundedAmount,
            eventData.OccurredAt);
        var appliedRefunds = ticket.ApplyCorrelatedDeferredRefunds();
        if (!markedRefund && !appliedDeferredPaid && appliedRefunds.Count == 0)
        {
            return ApplyOutcome.Unchanged;
        }

        await _tickets.UpdateAsync(ticket, autoSave: true);
        if (markedRefund)
        {
            await InsertReceiptAsync(eventData.Id);
        }

        if (appliedDeferredPaid && deferredPaidEventId is Guid deferredPaid)
        {
            await InsertReceiptAsync(deferredPaid);
        }

        foreach (var refundEventId in appliedRefunds)
        {
            await InsertReceiptAsync(refundEventId);
        }

        return ApplyOutcome.Applied;
    }

    private async Task<ApplyOutcome> InTransactionAsync(Func<Task<ApplyOutcome>> action)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        try
        {
            var outcome = await action();
            if (outcome == ApplyOutcome.NotReady)
            {
                return outcome;
            }

            await unitOfWork.CompleteAsync();
            return outcome;
        }
        catch (Exception exception) when (IsCommitConflict(exception))
        {
            _logger.LogInformation(
                exception,
                "Ticket payment transaction conflicted and will retry. Tenant={TenantId}.",
                _currentTenant.Id);
            return ApplyOutcome.NotReady;
        }
    }

    private async Task<bool> ReceiptExistsAsync(Guid eventId)
    {
        if (eventId == Guid.Empty)
        {
            return false;
        }

        return await _receipts.FindAsync(item =>
            item.EventId == eventId && item.Consumer == TicketFinanceEventReceipt.ConsumerName) is not null;
    }

    private Task InsertReceiptAsync(Guid eventId)
    {
        if (eventId == Guid.Empty)
        {
            return Task.CompletedTask;
        }

        return _receipts.InsertAsync(
            new TicketFinanceEventReceipt(
                _guids.Create(),
                _currentTenant.Id,
                eventId,
                TicketFinanceEventReceipt.ConsumerName),
            autoSave: true);
    }

    private static bool IsFullPayment(
        InvoiceByExternalReferenceDto? invoice,
        Guid? eventInvoiceId,
        Guid? eventPaymentRequestId,
        decimal paidAmount,
        string currencyCode)
    {
        if (invoice is null || invoice.TotalAmount <= 0 || paidAmount != invoice.TotalAmount)
        {
            return false;
        }

        if (invoice.Status != InvoiceStatus.Paid)
        {
            return false;
        }

        if (eventInvoiceId.HasValue && eventInvoiceId.Value != invoice.InvoiceId)
        {
            return false;
        }

        if (invoice.PaymentRequestId != eventPaymentRequestId)
        {
            return false;
        }

        return string.Equals(currencyCode, invoice.CurrencyCode, StringComparison.OrdinalIgnoreCase) &&
               !string.IsNullOrWhiteSpace(invoice.ExternalReference);
    }

    private static bool TryReadRefund(
        InvoiceByExternalReferenceDto? invoice,
        PaymentRefundedEto eventData,
        out Guid ticketId,
        out string reference)
    {
        ticketId = Guid.Empty;
        reference = string.Empty;
        if (invoice is null ||
            invoice.Status != InvoiceStatus.Paid ||
            invoice.TotalAmount <= 0 ||
            invoice.PaymentRequestId is null ||
            invoice.PaymentRequestId != eventData.PaymentRequestId ||
            eventData.RefundedAmount != eventData.Amount ||
            eventData.RefundedAmount != invoice.TotalAmount ||
            !string.Equals(eventData.CurrencyCode, invoice.CurrencyCode, StringComparison.OrdinalIgnoreCase) ||
            !HelpDeskTicketInvoiceReference.TryParse(invoice.ExternalReference, out ticketId))
        {
            return false;
        }

        reference = invoice.ExternalReference;
        return true;
    }

    private async Task<bool> IsEnabledAsync(Guid subjectId, Guid? tenantId)
    {
        if (await _features.IsEnabledAsync(HelpDeskFeatures.Names.TicketingInvoicePayment))
        {
            return true;
        }

        _logger.LogInformation(
            "HelpDesk invoice payment handling is off. Subject {SubjectId} is stored for a later delivery. Tenant={TenantId}.",
            subjectId,
            tenantId);
        return false;
    }

    private static bool IsCommitConflict(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            var name = current.GetType().Name;
            if (name is "AbpDbConcurrencyException" or "DbUpdateConcurrencyException")
            {
                return true;
            }

            if (name == "DbUpdateException" && IsUniqueViolation(current))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsUniqueViolation(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (ReadInt32(current, "Number") is 2601 or 2627)
            {
                return true;
            }

            // PostgreSQL unique_violation.
            if (current is System.Data.Common.DbException { SqlState: "23505" })
            {
                return true;
            }

            // SQLite has no SqlException.Number. 2067 is SQLITE_CONSTRAINT_UNIQUE.
            if (ReadInt32(current, "SqliteExtendedErrorCode") == 2067)
            {
                return true;
            }
        }

        return false;
    }

    private static int? ReadInt32(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(propertyName);
        if (property == null)
        {
            return null;
        }

        return property.GetValue(instance) switch
        {
            int number => number,
            Enum enumeration => Convert.ToInt32(enumeration, CultureInfo.InvariantCulture),
            _ => null
        };
    }

    private static bool IsInvoiceLink(string? linkedEntityType, Guid? linkedEntityId, out Guid invoiceId)
    {
        invoiceId = linkedEntityId ?? Guid.Empty;
        return invoiceId != Guid.Empty &&
               string.Equals(linkedEntityType, "Invoice", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTicketLink(string? linkedEntityType, Guid? linkedEntityId, out Guid ticketId)
    {
        ticketId = linkedEntityId ?? Guid.Empty;
        return ticketId != Guid.Empty &&
               string.Equals(linkedEntityType, HelpDeskTicketInvoiceReference.LinkedEntityType, StringComparison.Ordinal);
    }

    private enum ApplyOutcome
    {
        Applied,
        Duplicate,
        Unchanged,
        Missing,
        Deferred,
        NotReady
    }
}
