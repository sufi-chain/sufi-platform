using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.Manual;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

using BusinessException = Volo.Abp.BusinessException;

public class ManualBankTransferTests
{
    private static readonly DateTime Now = new(2026, 10, 29, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid PayerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OtherUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static Guid ActiveUserId = PayerId;

    [Fact]
    public async Task ManualTransfer_SubmitByPayer_Succeeds_ByOtherUser_Refused()
    {
        ActiveUserId = PayerId;
        try
        {
            var harness = Harness();
            var created = await harness.Payments.CreateAsync(new CreatePaymentDto
            {
                Amount = 100m,
                CurrencyCode = "USD",
                GatewayConfigId = harness.Gateway.Id,
                IdempotencyKey = "payer-submit"
            });

            ActiveUserId = OtherUserId;
            await Should.ThrowAsync<EntityNotFoundException>(() => harness.Payments.SubmitManualTransferAsync(
                created.Id,
                new SubmitManualTransferDto { TransferReference = "OTHER" }));

            ActiveUserId = PayerId;
            var submitted = await harness.Payments.SubmitManualTransferAsync(
                created.Id,
                new SubmitManualTransferDto { TransferReference = "TRX-OK" });
            submitted.ManualTransferReference.ShouldBe("TRX-OK");
        }
        finally
        {
            ActiveUserId = PayerId;
        }
    }

    [Fact]
    public async Task ManualPayment_PayerCancel_BeforeReference_FailsAndInvoiceReturnsToPending()
    {
        var harness = Harness();
        var created = await OpenTransferAsync(harness, "cancel-open");
        harness.Invoice.Status.ShouldBe(InvoiceStatus.WaitingForPayment);

        var cancelled = await harness.Payments.CancelManualTransferAsync(created.Id);

        cancelled.Status.ShouldBe(PaymentStatus.Failed);
        cancelled.FailureReason.ShouldBe(ManualTransferSettings.CancelledByPayer);
        await ApplyFailureAsync(harness);
        harness.Invoice.Status.ShouldBe(InvoiceStatus.Pending);
        harness.Invoice.PaymentRequestId.ShouldBeNull();
    }

    [Fact]
    public async Task ManualPayment_PayerCancel_AfterReference_Refused()
    {
        var harness = Harness();
        var created = await OpenTransferAsync(harness, "cancel-ref");
        await harness.Payments.SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto { TransferReference = "TRX-1" });

        var error = await Should.ThrowAsync<BusinessException>(() => harness.Payments.CancelManualTransferAsync(created.Id));

        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.InvalidStateTransition);
        harness.Stored.Status.ShouldBe(PaymentStatus.PendingManual);
        harness.Invoice.Status.ShouldBe(InvoiceStatus.WaitingForPayment);
    }

    [Fact]
    public async Task ManualPayment_PayerCancel_OtherUser_NotFound()
    {
        var harness = Harness();
        var created = await OpenTransferAsync(harness, "cancel-other");
        ActiveUserId = OtherUserId;
        try
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => harness.Payments.CancelManualTransferAsync(created.Id));
            harness.Stored.Status.ShouldBe(PaymentStatus.PendingManual);
        }
        finally
        {
            ActiveUserId = PayerId;
        }
    }

    [Fact]
    public async Task ManualPayment_NoReference_ExpiresAfterSetting_InvoicePending()
    {
        var invoice = IssuedInvoice();
        var stale = ManualPayment(invoice, tracking: 4, reference: null);
        stale.CreationTime = Now.AddHours(-49);
        invoice.BeginGatewayPayment(Guid.NewGuid(), stale.Id, ManualPaymentProviderConsts.ProviderKey, "expire", Now);
        var fresh = ManualPayment(invoice, tracking: 5, reference: null);
        fresh.CreationTime = Now.AddHours(-47);
        var rows = new List<PaymentRequest> { stale, fresh };

        await Expiry(rows, "48").ExpireStaleAsync();

        stale.Status.ShouldBe(PaymentStatus.Failed);
        stale.FailureReason.ShouldBe(ManualTransferSettings.Expired);
        fresh.Status.ShouldBe(PaymentStatus.PendingManual);
        await ApplyFailureAsync(invoice, stale);
        invoice.Status.ShouldBe(InvoiceStatus.Pending);
        invoice.PaymentRequestId.ShouldBeNull();
        ManualTransferSettings.ExpiryHours.ShouldBe("SufiFinance.Payments.ManualTransferExpiryHours");
        ManualTransferSettings.ExpiryHoursDefault.ShouldBe("72");
    }

    [Fact]
    public async Task ManualPayment_WithReference_DoesNotExpire()
    {
        var invoice = IssuedInvoice();
        var submitted = ManualPayment(invoice, tracking: 6, reference: null);
        submitted.RecordManualTransfer("TRX-KEEP", null);
        submitted.CreationTime = Now.AddHours(-200);
        var rows = new List<PaymentRequest> { submitted };

        await Expiry(rows, "1").ExpireStaleAsync();

        submitted.Status.ShouldBe(PaymentStatus.PendingManual);
        submitted.ManualTransferReference.ShouldBe("TRX-KEEP");
        submitted.GetDistributedEvents().ShouldNotContain(entry => entry.EventData is PaymentFailedEto);
    }

    [Fact]
    public void ZarinPalExpiry_Unchanged()
    {
        var now = Now.AddHours(80);
        var manual = ManualPayment(IssuedInvoice(), tracking: 7, reference: null);
        manual.CreationTime = Now;
        ManualTransferExpiry.IsOnlineRedirectDue(manual, now).ShouldBeFalse();
        Should.Throw<BusinessException>(() => manual.MarkExpired(Guid.NewGuid(), now));
        manual.Status.ShouldBe(PaymentStatus.PendingManual);

        var redirected = new PaymentRequest(
            Guid.NewGuid(), null, PayerId, 8, 10m, "IRR", Guid.NewGuid(), "ZarinPal",
            "callback-token", "https://pay.example", now.AddMinutes(-5));
        redirected.MarkRedirected("authority");
        ManualTransferExpiry.IsOnlineRedirectDue(redirected, now).ShouldBeTrue();
        ManualTransferExpiry.IsStale(redirected, now, 72).ShouldBeFalse();
        redirected.MarkExpired(Guid.NewGuid(), now);
        redirected.Status.ShouldBe(PaymentStatus.Expired);
        redirected.FailureReason.ShouldBe("PaymentExpired");
    }

    [Fact]
    public async Task RejectManual_RequiresReason_StoresFailureReason()
    {
        var harness = Harness();
        var created = await harness.Payments.CreateAsync(new CreatePaymentDto
        {
            Amount = 100m,
            CurrencyCode = "USD",
            GatewayConfigId = harness.Gateway.Id,
            IdempotencyKey = "reject-reason"
        });
        await harness.Payments.SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto { TransferReference = "TRX-REJ" });

        var missing = await Should.ThrowAsync<BusinessException>(() => harness.Admin.DecideManualAsync(
            created.Id,
            new DecideManualPaymentDto { Approve = false, Reason = "  " }));
        missing.Code.ShouldBe(SufiFinancePaymentsErrorCodes.RejectReasonRequired);
        harness.Stored.Status.ShouldBe(PaymentStatus.PendingManual);

        var rejected = await harness.Admin.DecideManualAsync(
            created.Id,
            new DecideManualPaymentDto { Approve = false, Reason = "Not our account" });
        rejected.Status.ShouldBe(PaymentStatus.Failed);
        rejected.FailureReason.ShouldBe("Not our account");
    }

    [Fact]
    public async Task RejectManual_OldCallWithoutReason_StillWorks()
    {
        var harness = Harness();
        var created = await harness.Payments.CreateAsync(new CreatePaymentDto
        {
            Amount = 100m,
            CurrencyCode = "USD",
            GatewayConfigId = harness.Gateway.Id,
            IdempotencyKey = "reject-old"
        });
        await harness.Payments.SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto { TransferReference = "TRX-OLD" });

        var rejected = await harness.Admin.DecideManualAsync(created.Id, false);

        rejected.Status.ShouldBe(PaymentStatus.Failed);
        rejected.FailureReason.ShouldBe(ManualTransferSettings.RejectedByAdmin);
    }

    [Fact]
    public async Task Request_returns_bank_instructions_without_a_redirect()
    {
        var provider = new ManualPaymentProvider();
        var result = await provider.RequestAsync(Context());

        result.Succeeded.ShouldBeTrue();
        result.GatewayReference.ShouldStartWith("manual-");
        var instructions = result.Transport.ShouldBeOfType<GatewayTransport.InstructionsTransport>();
        instructions.Fields[ManualPaymentProviderConsts.BankNameParameter].ShouldBe("Example Bank");
        instructions.Fields[ManualPaymentProviderConsts.IbanParameter].ShouldBe("IR120000000000000000000001");
        instructions.Fields[ManualPaymentProviderConsts.TrackingNumberParameter].ShouldBe("5001");
    }

    [Fact]
    public async Task Request_fails_when_the_account_details_are_missing()
    {
        var provider = new ManualPaymentProvider();
        var result = await provider.RequestAsync(Context(parameters: new Dictionary<string, string>()));

        result.Succeeded.ShouldBeFalse();
        result.Transport.ShouldBeNull();
        result.MessageKey.ShouldBe("Payments:Provider:Manual:MissingInstructions");
    }

    [Fact]
    public async Task Confirm_completes_the_payment_and_invoice_and_a_second_confirm_is_a_no_op()
    {
        var harness = Harness();
        var created = await harness.Payments.CreateAsync(new CreatePaymentDto
        {
            Amount = 100m,
            CurrencyCode = "USD",
            GatewayConfigId = harness.Gateway.Id,
            IdempotencyKey = "invoice-pay-1",
            LinkedEntityType = "Invoice",
            LinkedEntityId = harness.Invoice.Id
        });

        created.Status.ShouldBe(PaymentStatus.PendingManual);
        created.Transport.ShouldNotBeNull();
        created.Transport!.Type.ShouldBe(ManualPaymentProviderConsts.TransportType);
        created.Transport.HiddenFields[ManualPaymentProviderConsts.BankNameParameter].ShouldBe("Example Bank");

        var submitted = await harness.Payments.SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto
        {
            TransferReference = "TRX-100",
            ReceiptNote = "counter receipt 44"
        });
        submitted.Status.ShouldBe(PaymentStatus.PendingManual);
        submitted.ManualTransferReference.ShouldBe("TRX-100");
        submitted.ManualReceiptNote.ShouldBe("counter receipt 44");

        var again = await harness.Payments.SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto
        {
            TransferReference = "TRX-100",
            ReceiptNote = "counter receipt 44"
        });
        again.ManualTransferReference.ShouldBe("TRX-100");

        harness.Invoice.BeginGatewayPayment(Guid.NewGuid(), created.Id, ManualPaymentProviderConsts.ProviderKey, "invoice-pay-1", Now);

        var confirmed = await harness.Admin.DecideManualAsync(created.Id, approve: true);
        confirmed.Status.ShouldBe(PaymentStatus.Completed);
        confirmed.ProviderKey.ShouldBe(ManualPaymentProviderConsts.ProviderKey);

        var completed = harness.Stored.GetDistributedEvents()
            .Select(entry => entry.EventData)
            .OfType<PaymentCompletedEto>()
            .Single();
        harness.Invoice.CompleteGatewayPayment(
            completed.PaymentRequestId,
            completed.Amount,
            completed.CurrencyCode,
            completed.OccurredAt,
            Guid.NewGuid());
        harness.Invoice.Status.ShouldBe(InvoiceStatus.Paid);

        var repeated = await harness.Admin.DecideManualAsync(created.Id, approve: true);
        repeated.Status.ShouldBe(PaymentStatus.Completed);
        harness.Stored.GetDistributedEvents().Count(entry => entry.EventData is PaymentCompletedEto).ShouldBe(1);
        harness.Invoice.CompleteGatewayPayment(
            completed.PaymentRequestId,
            completed.Amount,
            completed.CurrencyCode,
            completed.OccurredAt,
            Guid.NewGuid());
        harness.Invoice.Status.ShouldBe(InvoiceStatus.Paid);
    }

    [Fact]
    public async Task Reject_fails_the_payment_and_returns_the_invoice_to_pending()
    {
        var harness = Harness();
        var created = await harness.Payments.CreateAsync(new CreatePaymentDto
        {
            Amount = harness.Invoice.TotalAmount,
            CurrencyCode = "USD",
            GatewayConfigId = harness.Gateway.Id,
            LinkedEntityType = "Invoice",
            LinkedEntityId = harness.Invoice.Id
        });
        await harness.Payments.SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto
        {
            TransferReference = "TRX-REJECT"
        });
        harness.Invoice.BeginGatewayPayment(Guid.NewGuid(), created.Id, ManualPaymentProviderConsts.ProviderKey, "reject-1", Now);

        var rejected = await harness.Admin.DecideManualAsync(created.Id, approve: false);
        rejected.Status.ShouldBe(PaymentStatus.Failed);

        var failed = harness.Stored.GetDistributedEvents()
            .Select(entry => entry.EventData)
            .OfType<PaymentFailedEto>()
            .Single();
        harness.Invoice.FailGatewayPayment(failed.PaymentRequestId, failed.FailureReason);
        harness.Invoice.Status.ShouldBe(InvoiceStatus.Pending);
        harness.Invoice.PaymentRequestId.ShouldBeNull();

        var repeated = await harness.Admin.DecideManualAsync(created.Id, approve: false);
        repeated.Status.ShouldBe(PaymentStatus.Failed);
        harness.Stored.GetDistributedEvents().Count(entry => entry.EventData is PaymentFailedEto).ShouldBe(1);
    }

    [Fact]
    public async Task Confirm_without_a_payer_reference_stays_pending()
    {
        var harness = Harness();
        var created = await harness.Payments.CreateAsync(new CreatePaymentDto
        {
            Amount = 100m,
            CurrencyCode = "USD",
            GatewayConfigId = harness.Gateway.Id
        });

        var error = await Should.ThrowAsync<BusinessException>(() => harness.Admin.DecideManualAsync(created.Id, approve: true));
        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.ManualTransferRequired);
        harness.Stored.Status.ShouldBe(PaymentStatus.PendingManual);
    }

    [Fact]
    public void Pending_manual_is_not_an_online_redirect_that_can_expire()
    {
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            null,
            PayerId,
            5001,
            100m,
            "USD",
            Guid.NewGuid(),
            ManualPaymentProviderConsts.ProviderKey,
            "callback-token",
            "https://pay.example",
            Now.AddMinutes(20));
        payment.MarkPendingManual("manual-1");

        var error = Should.Throw<BusinessException>(() => payment.MarkExpired(Guid.NewGuid(), Now.AddHours(1)));
        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.InvalidStateTransition);
        payment.Status.ShouldBe(PaymentStatus.PendingManual);
    }

    private static PaymentProviderContext Context(IReadOnlyDictionary<string, string>? parameters = null) =>
        new(
            Guid.NewGuid(),
            5001,
            100m,
            "USD",
            "https://pay.example/callback",
            GatewayEnvironment.Sandbox,
            parameters ?? Account());

    private static Dictionary<string, string> Account() => new(StringComparer.OrdinalIgnoreCase)
    {
        [ManualPaymentProviderConsts.BankNameParameter] = "Example Bank",
        [ManualPaymentProviderConsts.AccountHolderParameter] = "Sufi Labs",
        [ManualPaymentProviderConsts.IbanParameter] = "IR120000000000000000000001",
        [ManualPaymentProviderConsts.InstructionsParameter] = "Use the tracking number as the transfer description."
    };

    private static async Task<PaymentDto> OpenTransferAsync(HarnessState harness, string key)
    {
        var created = await harness.Payments.CreateAsync(new CreatePaymentDto
        {
            Amount = 100m,
            CurrencyCode = "USD",
            GatewayConfigId = harness.Gateway.Id,
            IdempotencyKey = key,
            LinkedEntityType = "Invoice",
            LinkedEntityId = harness.Invoice.Id
        });
        harness.Invoice.BeginGatewayPayment(Guid.NewGuid(), created.Id, ManualPaymentProviderConsts.ProviderKey, key, Now);
        return created;
    }

    private static async Task ApplyFailureAsync(HarnessState harness) =>
        await ApplyFailureAsync(harness.Invoice, harness.Stored);

    private static async Task ApplyFailureAsync(Invoice invoice, PaymentRequest payment)
    {
        var eto = payment.GetDistributedEvents().Select(entry => entry.EventData).OfType<PaymentFailedEto>().Single();
        var invoices = Substitute.For<IInvoiceRepository>();
        invoices.FindByPaymentRequestIdAsync(eto.PaymentRequestId).Returns(invoice);
        invoices.UpdateAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Invoice>());
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        await new PaymentFailedInvoiceEventHandler(invoices, tenant).HandleEventAsync(eto);
    }

    private static Invoice IssuedInvoice()
    {
        var invoice = new Invoice(Guid.NewGuid(), null, "INV-171", PayerId, "USD", "Paid plan", null, null, null);
        invoice.ReplaceLines(
            [new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "Paid plan", 1, 100m, 0, null, null, 0)],
            vatEnabled: false,
            vatPercent: 0);
        invoice.Issue(Guid.NewGuid(), Now, vatEnabled: false, vatPercent: 0);
        return invoice;
    }

    private static PaymentRequest ManualPayment(Invoice invoice, long tracking, string? reference)
    {
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            null,
            PayerId,
            tracking,
            100m,
            "USD",
            Guid.NewGuid(),
            ManualPaymentProviderConsts.ProviderKey,
            "callback-token",
            "https://pay.example",
            Now.AddMinutes(20),
            linkedEntityType: "Invoice",
            linkedEntityId: invoice.Id);
        payment.MarkPendingManual("manual-" + tracking);
        if (!string.IsNullOrWhiteSpace(reference))
        {
            payment.RecordManualTransfer(reference, null);
        }

        return payment;
    }

    private static ManualTransferExpiry Expiry(List<PaymentRequest> rows, string hours)
    {
        var repo = Substitute.For<IPaymentRequestRepository>();
        repo.GetQueryableAsync().Returns(rows.AsQueryable());
        repo.UpdateAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<PaymentRequest>());
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(ManualTransferSettings.ExpiryHours).Returns(hours);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        var executer = Substitute.For<IAsyncQueryableExecuter>();
        executer.ToListAsync(Arg.Any<IQueryable<PaymentRequest>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IQueryable<PaymentRequest>>().ToList());
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        return new ManualTransferExpiry(repo, settings, clock, SimpleGuidGenerator.Instance, executer, currentTenant);
    }

    private static HarnessState Harness()
    {
        var invoice = new Invoice(Guid.NewGuid(), null, "INV-439", PayerId, "USD", "Paid plan", null, null, null);
        invoice.ReplaceLines(
            [new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "Paid plan", 1, 100m, 0, null, null, 0)],
            vatEnabled: false,
            vatPercent: 0);
        invoice.Issue(Guid.NewGuid(), Now, vatEnabled: false, vatPercent: 0);
        invoice.TotalAmount.ShouldBe(100m);

        var gateway = new GatewayConfig(
            Guid.NewGuid(),
            null,
            "Bank transfer",
            ManualPaymentProviderConsts.ProviderKey,
            ["USD"],
            GatewayEnvironment.Sandbox);
        gateway.ReplaceEncryptedParameters(Account());

        PaymentRequest? stored = null;
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.InsertAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                stored = call.Arg<PaymentRequest>();
                return stored;
            });
        payments.UpdateAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                stored = call.Arg<PaymentRequest>();
                return stored;
            });
        payments.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => stored ?? throw new EntityNotFoundException(typeof(PaymentRequest), "missing"));

        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);

        var tracking = Substitute.For<IPaymentTrackingNumberProvider>();
        tracking.GetNextAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(5001L);

        var resolver = Substitute.For<IPaymentPublicBaseUrlResolver>();
        resolver.ResolveAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns("https://pay.example");

        var registry = new SufiPaymentProviderRegistry(
            [new ManualPaymentProvider()],
            Microsoft.Extensions.Options.Options.Create(new SufiPaymentProviderOptions
            {
                Descriptors = { new ProviderDescriptor(
                    ManualPaymentProvider.ProviderKey,
                    "Bank transfer",
                    ["USD", "IRR", "IRT"],
                    isSandboxOnly: false) }
            }),
            new ConfigurationBuilder().Build());

        var lazy = LazyProvider();
        var paymentService = new PaymentAppService(
            payments,
            gateways,
            tracking,
            registry,
            new PassthroughProtector(),
            SimpleGuidGenerator.Instance,
            new ConfigurationBuilder().Build(),
            resolver,
            PaymentTestDoubles.DisabledRecovery())
        {
            LazyServiceProvider = lazy
        };
        var admin = new AdminPaymentAppService(
            payments,
            gateways,
            registry,
            new PassthroughProtector(),
            SimpleGuidGenerator.Instance)
        {
            LazyServiceProvider = lazy
        };

        return new HarnessState(paymentService, admin, gateway, invoice, () => stored!);
    }

    private static AbpLazyServiceProvider LazyProvider()
    {
        var services = new ServiceCollection();
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns((Guid?)null);
        services.AddSingleton(currentTenant);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(_ => ActiveUserId);
        services.AddSingleton(currentUser);

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(Substitute.For<IStringLocalizerFactory>());
        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }

    private sealed class PassthroughProtector : IGatewayParameterProtector
    {
        public IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters) => parameters;
        public IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> parameters) => parameters;
    }

    private sealed class HarnessState(
        PaymentAppService payments,
        AdminPaymentAppService admin,
        GatewayConfig gateway,
        Invoice invoice,
        Func<PaymentRequest> stored)
    {
        public PaymentAppService Payments { get; } = payments;
        public AdminPaymentAppService Admin { get; } = admin;
        public GatewayConfig Gateway { get; } = gateway;
        public Invoice Invoice { get; } = invoice;
        public PaymentRequest Stored => stored();
    }
}
