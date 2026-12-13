using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Payments.Controllers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class PaymentCallbackSecurityTests
{
    private const string ZarinPal = "Shaparak.ZarinPal";
    private static readonly Guid TenantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task Callback_on_wrong_host_is_not_found()
    {
        var (payment, gateway) = RedirectedPayment(TenantId);
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByCallbackTokenAsync(payment.CallbackToken, Arg.Any<CancellationToken>()).Returns(payment);
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var logger = Substitute.For<ILogger<PaymentCallbackAppService>>();
        var service = CallbackService(payments, gateways, logger);

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            service.ProcessAsync(ZarinPal, new PaymentCallbackDto
            {
                CallbackToken = payment.CallbackToken,
                RequestHost = "evil.example"
            }));

        logger.ReceivedWithAnyArgs().Log(
            LogLevel.Warning,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception?>(),
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Tenant_payment_is_found_from_host_scope_when_host_matches()
    {
        var (payment, gateway) = RedirectedPayment(TenantId);
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByCallbackTokenAsync(payment.CallbackToken, Arg.Any<CancellationToken>()).Returns(payment);
        payments.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(payment);
        payments.UpdateAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<PaymentRequest>());
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var service = CallbackService(payments, gateways, Substitute.For<ILogger<PaymentCallbackAppService>>());

        var result = await service.ProcessAsync(ZarinPal, new PaymentCallbackDto
        {
            CallbackToken = payment.CallbackToken,
            RequestHost = "shop.example"
        });

        result.Status.ShouldBe(PaymentStatus.Completed);
        result.PublicOrigin.ShouldBe("https://shop.example");
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil")]
    public void Absolute_or_protocol_relative_payer_redirect_is_rejected(string uri)
    {
        Should.Throw<Volo.Abp.BusinessException>(() =>
                PaymentRequest.NormalizeRelativeRedirectUri(uri))
            .Code.ShouldBe(SufiFinancePaymentsErrorCodes.InvalidPayerRedirectUri);
    }

    [Fact]
    public void Relative_payer_redirect_is_accepted()
    {
        PaymentRequest.NormalizeRelativeRedirectUri("/panel/portal/finance/invoices")
            .ShouldBe("/panel/portal/finance/invoices");
    }

    [Fact]
    public void Result_redirect_uses_public_origin_and_default_path()
    {
        PaymentCallbackUrls.BuildResultRedirectUrl("https://shop.example", null)
            .ShouldBe("https://shop.example/panel/portal/finance/payment/result");
        PaymentCallbackUrls.BuildResultRedirectUrl("https://shop.example", "/panel/portal/finance/invoices")
            .ShouldBe("https://shop.example/panel/portal/finance/invoices");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Callback_controller_returns_302_to_result_page(string method)
    {
        var appService = Substitute.For<IPaymentCallbackAppService>();
        appService.ProcessAsync(Arg.Any<string>(), Arg.Any<PaymentCallbackDto>())
            .Returns(new PaymentDto
            {
                PublicOrigin = "https://shop.example",
                PayerRedirectUri = null,
                Status = PaymentStatus.Completed
            });

        var controller = new PaymentCallbackController(appService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    Request =
                    {
                        Method = method,
                        Host = new HostString("shop.example"),
                        QueryString = QueryString.Empty
                    }
                }
            }
        };

        var result = method == "GET"
            ? await controller.GetAsync(ZarinPal, "tok")
            : await controller.PostAsync(ZarinPal, "tok");

        var redirect = result.ShouldBeOfType<RedirectResult>();
        redirect.Permanent.ShouldBeFalse();
        redirect.Url.ShouldBe("https://shop.example/panel/portal/finance/payment/result");

        await appService.Received(1).ProcessAsync(
            ZarinPal,
            Arg.Is<PaymentCallbackDto>(dto =>
                dto.CallbackToken == "tok" && dto.RequestHost == "shop.example"));
    }

    [Fact]
    public async Task Cancelled_callback_controller_redirects_to_the_result_page()
    {
        var appService = Substitute.For<IPaymentCallbackAppService>();
        appService.ProcessAsync(Arg.Any<string>(), Arg.Any<PaymentCallbackDto>())
            .Returns(new PaymentDto
            {
                PublicOrigin = "https://shop.example",
                PayerRedirectUri = "/panel/portal/finance/invoices",
                Status = PaymentStatus.Failed,
                TrackingNumber = 42,
                FailureReason = "Payments:Provider:ZarinPal:CallbackRejected",
                Amount = 1100,
                GatewayReference = "A-secret-authority"
            });

        var http = new DefaultHttpContext();
        http.Request.Method = "GET";
        http.Request.Host = new HostString("shop.example");
        http.Request.QueryString = new QueryString("?Status=NOK&Authority=A-secret-authority");
        var controller = new PaymentCallbackController(appService)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };

        var redirect = (await controller.GetAsync(ZarinPal, "tok")).ShouldBeOfType<RedirectResult>();
        redirect.Url.ShouldBe("https://shop.example/panel/portal/finance/payment/result?tracking=42");
        redirect.Url.ShouldNotContain("NOK");
        redirect.Url.ShouldNotContain("A-secret-authority");
        redirect.Url.ShouldNotContain("1100");
        redirect.Url.ShouldNotContain("CallbackRejected");
    }

    [Fact]
    public void Failed_return_uses_the_result_page_and_ignores_the_invoice_list()
    {
        var url = PaymentReturnUrls.Build(
            "https://shop.example",
            PaymentStatus.Failed,
            9001,
            "/panel/portal/finance/invoices");

        url.ShouldBe("https://shop.example" + PaymentReturnUrls.FailureResultPath(9001));
        url.ShouldBe("https://shop.example/panel/portal/finance/payment/result?tracking=9001");
        url.ShouldNotContain("invoices");
        url.ShouldNotContain("Status=");
        url.ShouldNotContain("Authority");
        url.ShouldNotContain("amount");
    }

    [Theory]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Refunded)]
    public void Successful_return_keeps_the_relative_payer_path(PaymentStatus status)
    {
        PaymentReturnUrls.Build(
                "https://shop.example",
                status,
                9001,
                "/panel/portal/finance/invoices")
            .ShouldBe("https://shop.example/panel/portal/finance/invoices");
    }

    [Fact]
    public void Http_origin_is_preserved_on_the_failure_return()
    {
        PaymentReturnUrls.Build(
                "http://platform.offline.test:18080",
                PaymentStatus.Expired,
                5,
                "/panel/portal/finance/invoices")
            .ShouldBe("http://platform.offline.test:18080/panel/portal/finance/payment/result?tracking=5");
    }

    [Fact]
    public void Failure_return_does_not_follow_an_absolute_payer_path()
    {
        var url = PaymentReturnUrls.Build(
            "https://shop.example",
            PaymentStatus.Failed,
            12,
            "https://evil.example/phish");

        url.ShouldBe("https://shop.example/panel/portal/finance/payment/result?tracking=12");
        url.ShouldNotContain("evil.example");
    }

    private static (PaymentRequest Payment, GatewayConfig Gateway) RedirectedPayment(Guid? tenantId)
    {
        var gateway = new GatewayConfig(
            Guid.NewGuid(),
            tenantId,
            "ZarinPal gateway",
            ZarinPal,
            ["IRR"],
            GatewayEnvironment.Sandbox);
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            9001,
            1250,
            "IRR",
            gateway.Id,
            ZarinPal,
            "callback-token-security",
            "https://shop.example",
            new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc).AddMinutes(20));
        payment.MarkRedirected("authority-1");
        return (payment, gateway);
    }

    private static ILocalEventBus LocalEvents()
    {
        var bus = Substitute.For<ILocalEventBus>();
        bus.PublishAsync(Arg.Any<ETOs.PaymentFailedEto>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        return bus;
    }

    private static PaymentCallbackAppService CallbackService(
        IPaymentRequestRepository payments,
        IGatewayConfigRepository gateways,
        ILogger<PaymentCallbackAppService> logger)
    {
        var options = new SufiPaymentProviderOptions();
        options.Add(new ProviderDescriptor(ZarinPal, "ZarinPal", ["IRR"]));
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:EnabledProviders:0"] = ZarinPal,
                ["App:SelfUrl"] = "https://console.example"
            })
            .Build();
        var registry = new SufiPaymentProviderRegistry(
            [new CompletingProvider()],
            Options.Create(options),
            configuration);

        return new PaymentCallbackAppService(
            payments,
            gateways,
            registry,
            new PassthroughProtector(),
            SimpleGuidGenerator.Instance,
            new PaymentVerificationLock(new AlwaysLock()),
            LocalEvents(),
            logger)
        {
            LazyServiceProvider = LazyProvider()
        };
    }

    private static AbpLazyServiceProvider LazyProvider()
    {
        var services = new ServiceCollection();
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        services.AddSingleton(currentTenant);
        services.AddSingleton(Substitute.For<ICurrentUser>());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc));
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(Substitute.For<IStringLocalizerFactory>());
        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }

    private sealed class CompletingProvider : ISufiPaymentProvider
    {
        public string Key => ZarinPal;

        public Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentVerifyResult(
                true,
                context.Amount,
                "provider-ref",
                "OK",
                "Approved"));
        }

        public Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class PassthroughProtector : IGatewayParameterProtector
    {
        public IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters) => parameters;
        public IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> parameters) => parameters;
    }

    private sealed class AlwaysLock : IAbpDistributedLock
    {
        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(
            string name,
            TimeSpan timeout = default,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IAbpDistributedLockHandle?>(new Handle());
        }

        private sealed class Handle : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
