using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

/// <summary>
/// Captured payment on a cancelled or expired invoice (#194). Off until
/// <see cref="SufiFinanceSettings.OrphanedPaymentDisposition"/> is WalletCredit or RefundDue.
/// </summary>
public class OrphanedInvoicePaymentHandler : ITransientDependency
{
    public const string HostAdminRole = "ADMIN";

    private readonly ISettingProvider _settings;
    private readonly IWalletFundsIntegrationService _wallets;
    private readonly INotificationPublisher _notifications;
    private readonly IIdentityUserRepository _users;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IStringLocalizer<SufiFinanceResource> _localizer;

    public ILogger<OrphanedInvoicePaymentHandler> Logger { get; set; } =
        NullLogger<OrphanedInvoicePaymentHandler>.Instance;

    public OrphanedInvoicePaymentHandler(
        ISettingProvider settings,
        IWalletFundsIntegrationService wallets,
        INotificationPublisher notifications,
        IIdentityUserRepository users,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        IStringLocalizer<SufiFinanceResource> localizer)
    {
        _settings = settings;
        _wallets = wallets;
        _notifications = notifications;
        _users = users;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _localizer = localizer;
    }

    /// <summary>
    /// Returns true when the disposition is on and the invoice was updated.
    /// Returns false when the feature is off, so the caller keeps the historical no-op completion.
    /// </summary>
    public virtual async Task<bool> TryHandleAsync(Invoice invoice, PaymentCompletedEto payment)
    {
        var raw = await _settings.GetOrNullAsync(SufiFinanceSettings.OrphanedPaymentDisposition);
        if (!OrphanedPaymentDispositions.IsKnown(raw))
        {
            Logger.LogWarning(
                "Ignoring unknown orphaned-payment disposition '{Disposition}' for invoice {InvoiceId}.",
                raw,
                invoice.Id);
            return false;
        }

        var disposition = OrphanedPaymentDispositions.Normalize(raw);
        if (disposition == OrphanedPaymentDispositions.None)
        {
            return false;
        }

        if (payment.Amount != invoice.TotalAmount ||
            !string.Equals(payment.CurrencyCode, invoice.CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        }

        var refundDue = OrphanedPaymentDispositions.IsRefundDue(disposition);
        var alreadyRecorded = invoice.OrphanedPaymentRequestId == payment.PaymentRequestId;
        if (!alreadyRecorded && OrphanedPaymentDispositions.IsWalletCredit(disposition))
        {
            await CreditCustomerAsync(invoice, payment);
        }

        invoice.RecordOrphanedGatewayPayment(
            payment.PaymentRequestId,
            payment.Amount,
            payment.CurrencyCode,
            refundDue);

        if (!alreadyRecorded)
        {
            await AlertHostAsync(invoice, payment, disposition);
        }

        return true;
    }

    private async Task CreditCustomerAsync(Invoice invoice, PaymentCompletedEto payment)
    {
        var operation = new WalletOperationDto
        {
            OwnerType = "User",
            OwnerId = invoice.CustomerUserId.ToString(),
            CurrencyCode = payment.CurrencyCode,
            Amount = payment.Amount,
            IdempotencyKey = "invoice-orphan:" + payment.PaymentRequestId.ToString("N"),
            SourceType = "OrphanedPayment",
            SourceId = payment.PaymentRequestId.ToString(),
            Description = "Orphaned payment " + invoice.InvoiceNumber
        };

        // Own unit of work, same reason as a wallet top-up: the inbox unit of work rolls
        // back when another payment handler throws, and the idempotency claim would then
        // skip the credit on retry.
        try
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await _wallets.CreditAsync(operation);
            await unitOfWork.CompleteAsync();
            return;
        }
        catch (Exception exception) when (IsSingleConnectionNestedTransaction(exception))
        {
        }

        await _wallets.CreditAsync(operation);
    }

    private async Task AlertHostAsync(Invoice invoice, PaymentCompletedEto payment, string disposition)
    {
        try
        {
            using (_currentTenant.Change(null))
            {
                var admins = await _users.GetListByNormalizedRoleNameAsync(HostAdminRole);
                var recipients = admins.Where(user => user.IsActive).Select(user => user.Id).ToList();
                if (recipients.Count == 0)
                {
                    Logger.LogWarning(
                        "Orphaned payment {PaymentRequestId} on invoice {InvoiceId} has no host admin to alert.",
                        payment.PaymentRequestId,
                        invoice.Id);
                    return;
                }

                var amount = SufiMoneyFormat.Format(payment.Amount, CultureInfo.InvariantCulture);
                await _notifications.PublishAsync(
                    Text("Invoicing:OrphanedPaymentAlertTitle", "Payment captured on a closed invoice"),
                    Text(
                        "Invoicing:OrphanedPaymentAlertBody",
                        "Invoice {0} received {1} {2} while {3}. Disposition: {4}.",
                        invoice.InvoiceNumber,
                        amount,
                        payment.CurrencyCode,
                        invoice.Status.ToString(),
                        disposition),
                    recipients,
                    InboxNotificationSeverity.Warning,
                    category: "Finance",
                    source: "SufiFinance");
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(
                exception,
                "Host alert for orphaned payment {PaymentRequestId} failed.",
                payment.PaymentRequestId);
        }
    }

    private string Text(string key, string fallback, params object[] args)
    {
        var localized = args.Length == 0 ? _localizer[key] : _localizer[key, args];
        if (!localized.ResourceNotFound)
        {
            return localized.Value;
        }

        return args.Length == 0
            ? fallback
            : string.Format(CultureInfo.InvariantCulture, fallback, args);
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
