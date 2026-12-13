using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class OrphanedInvoicePaymentTests
{
    private static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Recording_a_refund_due_keeps_the_invoice_closed()
    {
        var invoice = ClosedInvoice(cancel: true);
        var paymentId = invoice.PaymentRequestId!.Value;

        invoice.RecordOrphanedGatewayPayment(paymentId, invoice.TotalAmount, invoice.CurrencyCode, refundDue: true);
        invoice.RecordOrphanedGatewayPayment(paymentId, invoice.TotalAmount, invoice.CurrencyCode, refundDue: false);

        invoice.Status.ShouldBe(InvoiceStatus.Cancelled);
        invoice.RefundDue.ShouldBeTrue();
        invoice.OrphanedPaymentRequestId.ShouldBe(paymentId);
        invoice.OrphanedPaymentAmount.ShouldBe(invoice.TotalAmount);
        invoice.PaidAt.ShouldBeNull();
    }

    [Fact]
    public void Wallet_credit_disposition_does_not_raise_the_refund_flag()
    {
        var invoice = ClosedInvoice(cancel: false);
        var paymentId = invoice.PaymentRequestId!.Value;

        invoice.RecordOrphanedGatewayPayment(paymentId, invoice.TotalAmount, "irr", refundDue: false);

        invoice.Status.ShouldBe(InvoiceStatus.Expired);
        invoice.RefundDue.ShouldBeFalse();
        invoice.OrphanedPaymentAmount.ShouldBe(invoice.TotalAmount);
    }

    [Fact]
    public void A_mismatched_orphan_is_rejected()
    {
        var invoice = ClosedInvoice(cancel: true);

        Should.Throw<BusinessException>(() =>
            invoice.RecordOrphanedGatewayPayment(
                invoice.PaymentRequestId!.Value,
                invoice.TotalAmount + 1,
                invoice.CurrencyCode,
                refundDue: true))
            .Code.ShouldBe(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
    }

    [Fact]
    public void An_open_invoice_cannot_be_recorded_as_orphaned()
    {
        var invoice = IssuedInvoice();

        Should.Throw<BusinessException>(() =>
            invoice.RecordOrphanedGatewayPayment(Guid.NewGuid(), invoice.TotalAmount, invoice.CurrencyCode, true))
            .Code.ShouldBe(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
    }

    [Fact]
    public void Silent_completion_still_leaves_a_closed_invoice_unpaid()
    {
        var invoice = ClosedInvoice(cancel: true);
        var paymentId = invoice.PaymentRequestId!.Value;

        invoice.CompleteGatewayPayment(paymentId, invoice.TotalAmount, invoice.CurrencyCode, Now, Guid.NewGuid());

        invoice.Status.ShouldBe(InvoiceStatus.Cancelled);
        invoice.RefundDue.ShouldBeFalse();
        invoice.OrphanedPaymentRequestId.ShouldBeNull();
    }

    [Fact]
    public async Task The_default_disposition_does_not_credit_or_flag()
    {
        var harness = new Harness(OrphanedPaymentDispositions.None);
        await harness.Handler.HandleEventAsync(harness.Payment());

        harness.Invoice.Status.ShouldBe(InvoiceStatus.Cancelled);
        harness.Invoice.RefundDue.ShouldBeFalse();
        await harness.Wallets.DidNotReceive().CreditAsync(Arg.Any<WalletOperationDto>());
        await harness.Notifications.DidNotReceive().PublishAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<IEnumerable<Guid>>(),
            Arg.Any<InboxNotificationSeverity>(),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<Dictionary<string, string>>());
    }

    [Fact]
    public async Task Wallet_credit_is_the_customer_wallet_and_alerts_the_host()
    {
        var harness = new Harness(OrphanedPaymentDispositions.WalletCredit);

        await harness.Handler.HandleEventAsync(harness.Payment());

        harness.Invoice.Status.ShouldBe(InvoiceStatus.Cancelled);
        harness.Invoice.RefundDue.ShouldBeFalse();
        harness.Invoice.OrphanedPaymentRequestId.ShouldBe(harness.PaymentId);
        harness.Credited.ShouldNotBeNull();
        harness.Credited!.OwnerType.ShouldBe("User");
        harness.Credited.OwnerId.ShouldBe(harness.Invoice.CustomerUserId.ToString());
        harness.Credited.Amount.ShouldBe(harness.Invoice.TotalAmount);
        harness.Credited.CurrencyCode.ShouldBe("IRR");
        harness.Credited.IdempotencyKey.ShouldBe("invoice-orphan:" + harness.PaymentId.ToString("N"));
        harness.AlertedUserIds.ShouldBe(new[] { harness.AdminId });
    }

    [Fact]
    public async Task Refund_due_flags_the_invoice_without_a_wallet_credit()
    {
        var harness = new Harness(OrphanedPaymentDispositions.RefundDue);

        await harness.Handler.HandleEventAsync(harness.Payment());

        harness.Invoice.RefundDue.ShouldBeTrue();
        harness.Invoice.Status.ShouldBe(InvoiceStatus.Cancelled);
        harness.Credited.ShouldBeNull();
        harness.AlertedUserIds.ShouldBe(new[] { harness.AdminId });
        await harness.Repository.Received(1).UpdateAsync(harness.Invoice, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_second_delivery_does_not_credit_again()
    {
        var harness = new Harness(OrphanedPaymentDispositions.WalletCredit);
        var payment = harness.Payment();

        await harness.Handler.HandleEventAsync(payment);
        harness.Idempotency.TryBeginAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid?>(),
                Arg.Any<TimeSpan?>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<string?>())
            .Returns(false);

        await harness.Handler.HandleEventAsync(payment);

        await harness.Wallets.Received(1).CreditAsync(Arg.Any<WalletOperationDto>());
    }

    [Fact]
    public async Task A_mismatched_amount_is_not_credited()
    {
        var harness = new Harness(OrphanedPaymentDispositions.WalletCredit);
        var payment = harness.Payment();
        payment.Amount += 1;

        var exception = await Should.ThrowAsync<BusinessException>(() => harness.Handler.HandleEventAsync(payment));

        exception.Code.ShouldBe(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        harness.Credited.ShouldBeNull();
        harness.Invoice.RefundDue.ShouldBeFalse();
    }

    [Fact]
    public void Orphaned_payment_disposition_defaults_to_off()
    {
        var context = new RecordingSettingDefinitionContext();
        new SufiFinanceSettingDefinitionProvider().Define(context);

        var definition = context.GetOrNull(SufiFinanceSettings.OrphanedPaymentDisposition);
        definition.ShouldNotBeNull();
        definition!.DefaultValue.ShouldBe(OrphanedPaymentDispositions.None);
        definition.IsVisibleToClients.ShouldBeFalse();
    }

    private static Invoice IssuedInvoice()
    {
        var invoice = new Invoice(Guid.NewGuid(), null, "INV-ORPHAN", Guid.NewGuid(), "IRR", "Plan", Now.AddDays(-1), null, null);
        invoice.ReplaceLines([new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "Plan", 1, 1000, 0, null, null, 0)]);
        invoice.Issue(Guid.NewGuid(), Now.AddDays(-2), vatEnabled: false, vatPercent: 0);
        return invoice;
    }

    private static Invoice ClosedInvoice(bool cancel)
    {
        var invoice = IssuedInvoice();
        var paymentId = Guid.NewGuid();
        invoice.BeginGatewayPayment(Guid.NewGuid(), paymentId, "Shaparak.ZarinPal", "attempt", Now.AddHours(-2));
        if (cancel)
        {
            invoice.Cancel("customer cancelled", Now.AddHours(-1), Guid.NewGuid());
        }
        else
        {
            invoice.Expire(Now, Guid.NewGuid());
        }

        return invoice;
    }

    private sealed class Harness
    {
        public Harness(string disposition)
        {
            Invoice = ClosedInvoice(cancel: true);
            PaymentId = Invoice.PaymentRequestId!.Value;
            AdminId = Guid.NewGuid();

            var settings = Substitute.For<ISettingProvider>();
            settings.GetOrNullAsync(SufiFinanceSettings.OrphanedPaymentDisposition).Returns(disposition);

            Wallets = Substitute.For<IWalletFundsIntegrationService>();
            Wallets.CreditAsync(Arg.Do<WalletOperationDto>(operation => Credited = operation))
                .Returns(new WalletOperationResultDto());

            Notifications = Substitute.For<INotificationPublisher>();
            Notifications.PublishAsync(
                    Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Do<IEnumerable<Guid>>(ids => AlertedUserIds = ids.ToArray()),
                    Arg.Any<InboxNotificationSeverity>(),
                    Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Any<Dictionary<string, string>>())
                .Returns(Task.CompletedTask);

            var users = Substitute.For<IIdentityUserRepository>();
            users.GetListByNormalizedRoleNameAsync(OrphanedInvoicePaymentHandler.HostAdminRole, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(new List<IdentityUser> { new(AdminId, "admin", "admin@sufichain.ir") });

            var tenant = Substitute.For<ICurrentTenant>();
            tenant.Change(Arg.Any<Guid?>()).Returns(_ => new Noop());

            var unitOfWork = Substitute.For<IUnitOfWork>();
            unitOfWork.CompleteAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
            var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
            unitOfWorkManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(unitOfWork);

            Idempotency = Substitute.For<IDistributedEventIdempotencyStore>();
            Idempotency.TryBeginAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<TimeSpan?>(),
                    Arg.Any<CancellationToken>(),
                    Arg.Any<string?>())
                .Returns(true);

            Repository = Substitute.For<IInvoiceRepository>();
            Repository.FindByPaymentRequestIdAsync(PaymentId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(Invoice);
            Repository.UpdateAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<Invoice>());

            var orphans = new OrphanedInvoicePaymentHandler(
                settings,
                Wallets,
                Notifications,
                users,
                tenant,
                unitOfWorkManager,
                new MissingLocalizer());
            Handler = new PaymentCompletedInvoiceEventHandler(
                Repository,
                Idempotency,
                tenant,
                new SequentialGuids(),
                orphans);
        }

        public Invoice Invoice { get; }
        public Guid PaymentId { get; }
        public Guid AdminId { get; }
        public PaymentCompletedInvoiceEventHandler Handler { get; }
        public IWalletFundsIntegrationService Wallets { get; }
        public INotificationPublisher Notifications { get; }
        public IDistributedEventIdempotencyStore Idempotency { get; }
        public IInvoiceRepository Repository { get; }
        public WalletOperationDto? Credited { get; private set; }
        public Guid[]? AlertedUserIds { get; private set; }

        public PaymentCompletedEto Payment() => new()
        {
            Id = Guid.NewGuid(),
            OccurredAt = Now,
            PaymentRequestId = PaymentId,
            Amount = Invoice.TotalAmount,
            CurrencyCode = Invoice.CurrencyCode,
            LinkedEntityType = "Invoice",
            LinkedEntityId = Invoice.Id,
            PayerUserId = Invoice.CustomerUserId
        };
    }

    private sealed class Noop : IDisposable
    {
        public void Dispose()
        {
        }
    }

    private sealed class SequentialGuids : Volo.Abp.Guids.IGuidGenerator
    {
        public Guid Create() => Guid.NewGuid();
    }

    private sealed class MissingLocalizer : IStringLocalizer<SufiFinanceResource>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: true);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class RecordingSettingDefinitionContext : ISettingDefinitionContext
    {
        private readonly List<SettingDefinition> _definitions = [];

        public SettingDefinition? GetOrNull(string name) =>
            _definitions.FirstOrDefault(item => item.Name == name);

        public IReadOnlyList<SettingDefinition> GetAll() => _definitions;

        public void Add(params SettingDefinition[] definitions) => _definitions.AddRange(definitions);
    }
}
