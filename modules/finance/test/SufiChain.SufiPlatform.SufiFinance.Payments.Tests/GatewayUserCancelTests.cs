using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using SufiChain.SufiPlatform.SufiFinance.Payments.Virtual;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// FIN-35: cancelling at the gateway must not complete the payment or credit a wallet.
/// A Virtual return with no Decision stays Redirected: that landing is the admin-confirm
/// path (see VirtualWalletDepositTests), not a user cancel. An invalid Decision is the cancel.
/// </summary>
public class GatewayUserCancelTests
{
    private const string ZarinPal = ShaparakZarinPalPaymentProvider.ProviderKey;
    private const string Virtual = VirtualPaymentProvider.ProviderKey;
    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ZarinPalCallback_StatusNok_PaymentFailed_NoCredit_InvoicePayable()
    {
        var http = Substitute.For<IHttpClientFactory>();
        var (payment, invoice) = await RunCallbackAsync(
            ZarinPal,
            "authority-nok",
            new Dictionary<string, string> { ["Status"] = "NOK", ["Authority"] = "authority-nok" },
            new ShaparakZarinPalPaymentProvider(http, Options.Create(new ZarinPalPaymentProviderOptions()), NullLogger<ShaparakZarinPalPaymentProvider>.Instance),
            new VirtualPaymentProvider());

        payment.Status.ShouldBe(PaymentStatus.Failed);
        CompletedEvents(payment).ShouldBeEmpty();
        invoice.Status.ShouldBe(InvoiceStatus.Pending);
        http.DidNotReceive().CreateClient(Arg.Any<string>());
    }

    [Fact]
    public async Task VirtualCallback_InvalidDecision_PaymentFailed_NoCredit()
    {
        var (payment, _) = await RunCallbackAsync(
            Virtual,
            "virtual-invalid",
            new Dictionary<string, string>
            {
                ["Decision"] = "Nope",
                ["virtualReference"] = "virtual-invalid"
            },
            new ShaparakZarinPalPaymentProvider(Substitute.For<IHttpClientFactory>(), Options.Create(new ZarinPalPaymentProviderOptions()), NullLogger<ShaparakZarinPalPaymentProvider>.Instance),
            new VirtualPaymentProvider());

        payment.Status.ShouldBe(PaymentStatus.Failed);
        CompletedEvents(payment).ShouldBeEmpty();
    }

    [Fact]
    public async Task VirtualCallback_MissingDecision_PaymentFailed()
    {
        // A blank Decision is the redirect landing, not a cancel. Failing it would close
        // a wallet top-up before the admin can confirm it.
        var (payment, invoice) = await RunCallbackAsync(
            Virtual,
            "virtual-open",
            new Dictionary<string, string> { ["virtualReference"] = "virtual-open" },
            [
                new ShaparakZarinPalPaymentProvider(Substitute.For<IHttpClientFactory>(), Options.Create(new ZarinPalPaymentProviderOptions()), NullLogger<ShaparakZarinPalPaymentProvider>.Instance),
                new VirtualPaymentProvider()
            ],
            applyInvoiceFailure: false);

        payment.Status.ShouldBe(PaymentStatus.Redirected);
        CompletedEvents(payment).ShouldBeEmpty();
        invoice.Status.ShouldBe(InvoiceStatus.WaitingForPayment);
    }

    [Fact]
    public async Task FailedPayment_CanRetry_NewAttemptPays()
    {
        var providers = new ISufiPaymentProvider[]
        {
            new ShaparakZarinPalPaymentProvider(Substitute.For<IHttpClientFactory>(), Options.Create(new ZarinPalPaymentProviderOptions()), NullLogger<ShaparakZarinPalPaymentProvider>.Instance),
            new VirtualPaymentProvider()
        };
        var invoice = IssuedInvoice();
        var failed = RedirectedPayment(ZarinPal, "authority-retry", invoice.Id, 41);
        invoice.BeginGatewayPayment(Guid.NewGuid(), failed.Id, ZarinPal, "attempt-1", Now);
        await CallbackAsync(failed, ZarinPal, new Dictionary<string, string> { ["Status"] = "NOK", ["Authority"] = "authority-retry" }, providers);
        failed.Status.ShouldBe(PaymentStatus.Failed);
        invoice.FailGatewayPayment(failed.Id, failed.FailureReason);
        invoice.Status.ShouldBe(InvoiceStatus.Pending);

        var paid = RedirectedPayment(Virtual, "virtual-retry", invoice.Id, 42);
        invoice.BeginGatewayPayment(Guid.NewGuid(), paid.Id, Virtual, "attempt-2", Now);
        await CallbackAsync(
            paid,
            Virtual,
            new Dictionary<string, string> { ["Decision"] = "Approve", ["virtualReference"] = "virtual-retry" },
            providers);
        paid.Status.ShouldBe(PaymentStatus.Completed);
        invoice.CompleteGatewayPayment(paid.Id, paid.Amount, paid.CurrencyCode, Now, Guid.NewGuid());
        invoice.Status.ShouldBe(InvoiceStatus.Paid);
        CompletedEvents(failed).ShouldBeEmpty();
        CompletedEvents(paid).Count.ShouldBe(1);

        await CallbackAsync(
            paid,
            Virtual,
            new Dictionary<string, string> { ["Decision"] = "Approve", ["virtualReference"] = "virtual-retry" },
            providers);
        CompletedEvents(paid).Count.ShouldBe(1);
    }

    private static Task<(PaymentRequest Payment, Invoice Invoice)> RunCallbackAsync(
        string providerKey,
        string reference,
        Dictionary<string, string> values,
        params ISufiPaymentProvider[] providers)
    {
        return RunCallbackAsync(providerKey, reference, values, (IReadOnlyList<ISufiPaymentProvider>)providers, applyInvoiceFailure: true);
    }

    private static async Task<(PaymentRequest Payment, Invoice Invoice)> RunCallbackAsync(
        string providerKey,
        string reference,
        Dictionary<string, string> values,
        IReadOnlyList<ISufiPaymentProvider> providers,
        bool applyInvoiceFailure)
    {
        var invoice = IssuedInvoice();
        var payment = RedirectedPayment(providerKey, reference, invoice.Id, 40);
        invoice.BeginGatewayPayment(Guid.NewGuid(), payment.Id, providerKey, "attempt", Now);
        await CallbackAsync(payment, providerKey, values, providers);
        if (applyInvoiceFailure && payment.Status == PaymentStatus.Failed)
        {
            invoice.FailGatewayPayment(payment.Id, payment.FailureReason);
        }

        return (payment, invoice);
    }

    private static async Task CallbackAsync(
        PaymentRequest payment,
        string providerKey,
        Dictionary<string, string> values,
        IReadOnlyList<ISufiPaymentProvider> providers)
    {
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByCallbackTokenAsync(payment.CallbackToken, Arg.Any<CancellationToken>()).Returns(payment);
        payments.GetAsync(payment.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(payment);
        payments.UpdateAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<PaymentRequest>());
        var gateway = new GatewayConfig(payment.GatewayConfigId, null, providerKey, providerKey, ["IRR"], GatewayEnvironment.Sandbox);
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(payment.GatewayConfigId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var bus = Substitute.For<ILocalEventBus>();
        bus.PublishAsync(Arg.Any<PaymentFailedEto>(), Arg.Any<bool>()).Returns(Task.CompletedTask);

        var options = new SufiPaymentProviderOptions();
        foreach (var provider in providers)
        {
            options.Add(new ProviderDescriptor(provider.Key, provider.Key, ["IRR"], isSandboxOnly: provider.Key == Virtual));
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SufiFinance:Payments:EnabledProviders:0"] = ZarinPal,
            ["SufiFinance:Payments:EnabledProviders:1"] = Virtual
        }).Build();
        var service = new PaymentCallbackAppService(
            payments,
            gateways,
            new SufiPaymentProviderRegistry(providers, Options.Create(options), configuration),
            new PassthroughProtector(),
            SimpleGuidGenerator.Instance,
            new PaymentVerificationLock(new AlwaysLock()),
            bus,
            Substitute.For<ILogger<PaymentCallbackAppService>>())
        {
            LazyServiceProvider = LazyProvider()
        };

        await service.ProcessAsync(providerKey, new PaymentCallbackDto
        {
            CallbackToken = payment.CallbackToken!,
            RequestHost = "shop.example",
            Values = values
        });
    }

    private static Invoice IssuedInvoice()
    {
        var invoice = new Invoice(Guid.NewGuid(), null, "INV-20261128-CANCEL", Guid.NewGuid(), "IRR", "Cancel guard", null, null, null);
        invoice.ReplaceLines([new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "Item", 1, 1000, 0, null, null, 0)], vatEnabled: false, vatPercent: 0);
        invoice.Issue(Guid.NewGuid(), Now, vatEnabled: false, vatPercent: 0);
        return invoice;
    }

    private static PaymentRequest RedirectedPayment(string providerKey, string reference, Guid invoiceId, long tracking)
    {
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            tracking,
            1000,
            "IRR",
            Guid.NewGuid(),
            providerKey,
            "callback-" + tracking,
            "https://shop.example",
            Now.AddMinutes(20),
            linkedEntityType: "Invoice",
            linkedEntityId: invoiceId);
        payment.MarkRedirected(reference);
        return payment;
    }

    private static List<PaymentCompletedEto> CompletedEvents(PaymentRequest payment) =>
        payment.GetDistributedEvents().Select(entry => entry.EventData).OfType<PaymentCompletedEto>().ToList();

    private static AbpLazyServiceProvider LazyProvider()
    {
        var services = new ServiceCollection();
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        services.AddSingleton(currentTenant);
        services.AddSingleton(Substitute.For<ICurrentUser>());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }

    private sealed class PassthroughProtector : IGatewayParameterProtector
    {
        public IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters) => parameters;
        public IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> parameters) => parameters;
    }

    private sealed class AlwaysLock : IAbpDistributedLock
    {
        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
            => Task.FromResult<IAbpDistributedLockHandle?>(new Handle());

        private sealed class Handle : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
