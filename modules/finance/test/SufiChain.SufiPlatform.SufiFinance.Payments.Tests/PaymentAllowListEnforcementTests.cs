using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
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

// The shared framework defines SufiChain.SufiPlatform.BusinessException, which shadows
// the ABP base type from this namespace. The registry and app services throw the ABP type.
using BusinessException = Volo.Abp.BusinessException;

/// <summary>
/// DEBT-149: once the full Finance module is composed on Staging/Production the host
/// allow-list (<c>SufiFinance:Payments:EnabledProviders</c> and
/// <c>SufiFinance:Payments:AllowedEnvironments</c>) is the only gateway switch.
/// These tests pin the five enforcement points in both host and tenant scope.
/// </summary>
public class PaymentAllowListEnforcementTests
{
    private const string ZarinPal = "Shaparak.ZarinPal";
    private const string Mellat = "Shaparak.Mellat";
    private const string Virtual = "Virtual";
    private const string EnabledTestProvider = "Test.Enabled";
    private const string DisabledTestProvider = "Test.Disabled";

    private const string HostScope = null!;
    private const string TenantScope = "11111111-1111-1111-1111-111111111111";

    // 1. Provider registry --------------------------------------------------------

    [Fact]
    public void Core_configuration_resolves_only_the_allow_listed_providers()
    {
        var registry = CoreRegistry();

        registry.IsEnabled(ZarinPal).ShouldBeTrue();
        registry.IsEnabled(EnabledTestProvider).ShouldBeTrue();
        registry.IsEnabled(Mellat).ShouldBeFalse();
        registry.IsEnabled(Virtual).ShouldBeFalse();
        registry.IsEnabled(DisabledTestProvider).ShouldBeFalse();

        registry.GetDescriptors().Select(descriptor => descriptor.Key)
            .ShouldBe(new[] { ZarinPal, EnabledTestProvider }, ignoreOrder: true);

        // A disabled provider is indistinguishable from an unknown one.
        Should.Throw<BusinessException>(() => registry.GetProvider(Mellat))
            .Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);
        Should.Throw<BusinessException>(() => registry.GetDescriptor(Virtual))
            .Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);
        Should.Throw<BusinessException>(() => registry.GetProvider(DisabledTestProvider))
            .Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);

        // Composed descriptors stay readable for history views.
        registry.TryGetDescriptor(Mellat).ShouldNotBeNull().Key.ShouldBe(Mellat);
        registry.TryGetDescriptor(Virtual).ShouldNotBeNull().Key.ShouldBe(Virtual);
    }

    [Fact]
    public void Development_configuration_enables_every_composed_provider_and_environment()
    {
        var registry = DevelopmentRegistry();

        registry.GetDescriptors().Select(descriptor => descriptor.Key)
            .ShouldBe(new[] { ZarinPal, Mellat, Virtual, EnabledTestProvider, DisabledTestProvider }, ignoreOrder: true);
        registry.IsEnabled(Virtual).ShouldBeTrue();
        registry.IsEnvironmentAllowed(GatewayEnvironment.Sandbox).ShouldBeTrue();
        registry.IsEnvironmentAllowed(GatewayEnvironment.Production).ShouldBeTrue();
    }

    [Fact]
    public void Environment_allow_list_is_enforced()
    {
        var registry = SandboxOnlyRegistry();

        registry.IsEnvironmentAllowed(GatewayEnvironment.Sandbox).ShouldBeTrue();
        registry.IsEnvironmentAllowed(GatewayEnvironment.Production).ShouldBeFalse();
    }

    // 2. Admin list / create ------------------------------------------------------

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point2_admin_provider_picker_lists_only_enabled_providers(string? tenantScope)
    {
        var service = AdminGatewayService(CoreRegistry(), ResolveTenant(tenantScope), CoreConfiguration());

        var providers = await service.GetProvidersAsync();

        providers.Select(provider => provider.Key)
            .ShouldBe(new[] { ZarinPal, EnabledTestProvider }, ignoreOrder: true);
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point2_admin_cannot_create_a_gateway_for_a_disabled_provider(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var repository = Substitute.For<IGatewayConfigRepository>();
        var service = AdminGatewayService(CoreRegistry(), tenantId, CoreConfiguration(), repository);

        foreach (var disabled in new[] { Mellat, Virtual, DisabledTestProvider })
        {
            var error = await Should.ThrowAsync<BusinessException>(() =>
                service.CreateAsync(NewGatewayInput(disabled)));
            error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);
        }

        await repository.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point2_admin_can_create_a_gateway_for_an_enabled_provider_in_host_and_tenant(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var repository = Substitute.For<IGatewayConfigRepository>();
        repository.InsertAsync(Arg.Any<GatewayConfig>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<GatewayConfig>());
        var service = AdminGatewayService(CoreRegistry(), tenantId, CoreConfiguration(), repository);

        var created = await service.CreateAsync(NewGatewayInput(EnabledTestProvider));

        created.ProviderKey.ShouldBe(EnabledTestProvider);
        await repository.Received(1).InsertAsync(
            Arg.Is<GatewayConfig>(gateway => gateway.TenantId == tenantId && gateway.ProviderKey == EnabledTestProvider),
            true,
            Arg.Any<CancellationToken>());
    }

    // 3. Compatible gateway resolution -------------------------------------------

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point3_compatible_gateways_exclude_a_disabled_provider(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var repository = Substitute.For<IGatewayConfigRepository>();
        repository.GetCompatibleListAsync(Arg.Any<string>(), Arg.Any<GatewayEnvironment?>(), Arg.Any<CancellationToken>())
            .Returns([Gateway(ZarinPal, GatewayEnvironment.Sandbox, tenantId), Gateway(Mellat, GatewayEnvironment.Sandbox, tenantId)]);
        var service = PaymentService(CoreRegistry(), tenantId, CoreConfiguration(), repository);

        var gateways = await service.GetCompatibleGatewaysAsync("IRR");

        gateways.Select(gateway => gateway.ProviderKey).ShouldBe(new[] { ZarinPal });
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point3_compatible_gateways_exclude_a_disallowed_environment(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var repository = Substitute.For<IGatewayConfigRepository>();
        repository.GetCompatibleListAsync(Arg.Any<string>(), Arg.Any<GatewayEnvironment?>(), Arg.Any<CancellationToken>())
            .Returns([Gateway(ZarinPal, GatewayEnvironment.Production, tenantId)]);
        var service = PaymentService(SandboxOnlyRegistry(), tenantId, SandboxOnlyConfiguration(), repository);

        var gateways = await service.GetCompatibleGatewaysAsync("IRR");

        gateways.ShouldBeEmpty();
    }

    // 4. Payment creation ---------------------------------------------------------

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point4_create_payment_rejects_a_disabled_provider(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var gateway = Gateway(Mellat, GatewayEnvironment.Sandbox, tenantId);
        var service = PaymentService(CoreRegistry(), tenantId, CoreConfiguration(), GatewayRepository(gateway));

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(NewPaymentInput(gateway)));

        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point4_create_payment_rejects_a_disallowed_environment(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var gateway = Gateway(ZarinPal, GatewayEnvironment.Production, tenantId);
        var service = PaymentService(SandboxOnlyRegistry(), tenantId, SandboxOnlyConfiguration(), GatewayRepository(gateway));

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(NewPaymentInput(gateway)));

        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point4_create_payment_is_allowed_for_an_enabled_provider(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var gateway = Gateway(ZarinPal, GatewayEnvironment.Sandbox, tenantId);
        var service = PaymentService(CoreRegistry(), tenantId, CoreConfiguration(), GatewayRepository(gateway));

        var payment = await service.CreateAsync(NewPaymentInput(gateway));

        payment.ProviderKey.ShouldBe(ZarinPal);
        payment.Status.ShouldBe(PaymentStatus.Redirected);
    }

    // 5. Callbacks and webhooks ---------------------------------------------------

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point5_callback_rejects_a_disabled_provider(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var (payment, gateway) = RedirectedPair(Mellat, GatewayEnvironment.Sandbox, tenantId);
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByCallbackTokenAsync(payment.CallbackToken, Arg.Any<CancellationToken>()).Returns(payment);
        payments.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(payment);
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var service = CallbackService(CoreRegistry(), payments, gateways);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            service.ProcessAsync(Mellat, new PaymentCallbackDto
            {
                CallbackToken = payment.CallbackToken,
                RequestHost = "pay.example"
            }));

        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point5_callback_completes_for_an_enabled_provider(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var (payment, gateway) = RedirectedPair(ZarinPal, GatewayEnvironment.Sandbox, tenantId);
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByCallbackTokenAsync(payment.CallbackToken, Arg.Any<CancellationToken>()).Returns(payment);
        payments.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(payment);
        payments.UpdateAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<PaymentRequest>());
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var service = CallbackService(CoreRegistry(), payments, gateways);

        var result = await service.ProcessAsync(ZarinPal, new PaymentCallbackDto
        {
            CallbackToken = payment.CallbackToken,
            RequestHost = "pay.example"
        });

        result.Status.ShouldBe(PaymentStatus.Completed);
        result.PublicOrigin.ShouldBe("https://pay.example");
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Point5_webhook_rejects_a_disabled_provider(string? tenantScope)
    {
        _ = ResolveTenant(tenantScope);
        var service = CallbackService(
            CoreRegistry(),
            Substitute.For<IPaymentRequestRepository>(),
            Substitute.For<IGatewayConfigRepository>());

        var error = await Should.ThrowAsync<BusinessException>(() =>
            service.ProcessWebhookAsync(Mellat, new PaymentWebhookDto { Body = "{}" }));

        error.Code.ShouldBe(SufiFinancePaymentsErrorCodes.UnknownProvider);
    }

    // Virtual approval ------------------------------------------------------------

    [Fact]
    public async Task Decide_virtual_returns_not_found_when_virtual_is_not_enabled()
    {
        var (payment, gateway) = RedirectedPair(Virtual, GatewayEnvironment.Sandbox, null);
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByTrackingNumberAsync(payment.TrackingNumber, Arg.Any<CancellationToken>()).Returns(payment);
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var service = AdminPaymentService(CoreRegistry(), null, payments, gateways);

        await Should.ThrowAsync<EntityNotFoundException>(() => service.DecideVirtualAsync(payment.TrackingNumber, true));
    }

    [Theory]
    [InlineData(HostScope)]
    [InlineData(TenantScope)]
    public async Task Decide_virtual_completes_when_virtual_is_enabled(string? tenantScope)
    {
        var tenantId = ResolveTenant(tenantScope);
        var (payment, gateway) = RedirectedPair(Virtual, GatewayEnvironment.Sandbox, tenantId);
        var payments = Substitute.For<IPaymentRequestRepository>();
        payments.FindByTrackingNumberAsync(payment.TrackingNumber, Arg.Any<CancellationToken>()).Returns(payment);
        payments.UpdateAsync(Arg.Any<PaymentRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<PaymentRequest>());
        var gateways = Substitute.For<IGatewayConfigRepository>();
        gateways.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        var service = AdminPaymentService(DevelopmentRegistry(), tenantId, payments, gateways);

        var result = await service.DecideVirtualAsync(payment.TrackingNumber, true);

        result.Status.ShouldBe(PaymentStatus.Completed);
    }

    // -----------------------------------------------------------------------------

    private static Guid? ResolveTenant(string? scope) => scope is null ? null : Guid.Parse(scope);

    private static IConfiguration CoreConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SufiFinance:Payments:EnabledProviders:0"] = ZarinPal,
            ["SufiFinance:Payments:EnabledProviders:1"] = EnabledTestProvider,
            ["App:SelfUrl"] = "https://console.example"
        })
        .Build();

    private static IConfiguration SandboxOnlyConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SufiFinance:Payments:EnabledProviders:0"] = ZarinPal,
            ["SufiFinance:Payments:AllowedEnvironments:0"] = "Sandbox",
            ["App:SelfUrl"] = "https://console.example"
        })
        .Build();

    private static IConfiguration DevelopmentConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["App:SelfUrl"] = "https://console.example"
        })
        .Build();

    private static ISufiPaymentProviderRegistry CoreRegistry() => Registry(CoreConfiguration());

    private static ISufiPaymentProviderRegistry SandboxOnlyRegistry() => Registry(SandboxOnlyConfiguration());

    private static ISufiPaymentProviderRegistry DevelopmentRegistry() => Registry(DevelopmentConfiguration());

    private static ISufiPaymentProviderRegistry Registry(IConfiguration configuration)
    {
        var options = new SufiPaymentProviderOptions();
        foreach (var descriptor in Descriptors())
        {
            options.Add(descriptor);
        }

        return new SufiPaymentProviderRegistry(Providers(), Options.Create(options), configuration);
    }

    private static IEnumerable<ProviderDescriptor> Descriptors() =>
    [
        new ProviderDescriptor(ZarinPal, "ZarinPal", ["IRR"],
        [
            new ProviderParameterDescriptor("MerchantId", "Merchant ID", GatewayParameterType.Text)
        ]),
        new ProviderDescriptor(Mellat, "Mellat", ["IRR"]),
        new ProviderDescriptor(Virtual, "Virtual", ["IRR"], isSandboxOnly: true),
        new ProviderDescriptor(EnabledTestProvider, "Test Enabled", ["IRR"]),
        new ProviderDescriptor(DisabledTestProvider, "Test Disabled", ["IRR"])
    ];

    private static IEnumerable<ISufiPaymentProvider> Providers() =>
    [
        new StubProvider(ZarinPal),
        new StubProvider(Mellat),
        new StubProvider(Virtual),
        new StubProvider(EnabledTestProvider),
        new StubProvider(DisabledTestProvider)
    ];

    private static GatewayConfig Gateway(string providerKey, GatewayEnvironment environment, Guid? tenantId) =>
        new(Guid.NewGuid(), tenantId, $"{providerKey}-gateway", providerKey, ["IRR"], environment);

    private static IGatewayConfigRepository GatewayRepository(GatewayConfig gateway)
    {
        var repository = Substitute.For<IGatewayConfigRepository>();
        repository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(gateway);
        repository.InsertAsync(Arg.Any<GatewayConfig>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<GatewayConfig>());
        return repository;
    }

    private static (PaymentRequest Payment, GatewayConfig Gateway) RedirectedPair(
        string providerKey,
        GatewayEnvironment environment,
        Guid? tenantId)
    {
        var gateway = Gateway(providerKey, environment, tenantId);
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            5001,
            1250,
            "IRR",
            gateway.Id,
            providerKey,
            "callback-token",
            "https://pay.example",
            new DateTime(2026, 10, 11, 12, 0, 0, DateTimeKind.Utc).AddMinutes(20));
        payment.MarkRedirected($"reference-{providerKey}");
        return (payment, gateway);
    }

    private static SaveGatewayConfigDto NewGatewayInput(string providerKey) => new()
    {
        Name = $"{providerKey} gateway",
        ProviderKey = providerKey,
        IsActive = true,
        TimeoutMinutes = SufiFinancePaymentsConsts.DefaultTimeoutMinutes,
        Environment = GatewayEnvironment.Sandbox,
        SupportedCurrencyCodes = ["IRR"],
        Parameters = []
    };

    private static CreatePaymentDto NewPaymentInput(GatewayConfig gateway) => new()
    {
        Amount = 1000,
        CurrencyCode = "IRR",
        GatewayConfigId = gateway.Id
    };

    private static AdminGatewayConfigAppService AdminGatewayService(
        ISufiPaymentProviderRegistry registry,
        Guid? tenantId,
        IConfiguration configuration,
        IGatewayConfigRepository? repository = null)
    {
        var resolver = Substitute.For<IPaymentPublicBaseUrlResolver>();
        resolver.ResolveAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns("https://pay.example");
        var domainStore = Substitute.For<ITenantDomainStore>();
        domainStore.FindPrimaryHostAsync(Arg.Any<Guid>()).Returns((string?)null);

        return new AdminGatewayConfigAppService(
            repository ?? Substitute.For<IGatewayConfigRepository>(),
            registry,
            new StubProtector(),
            SimpleGuidGenerator.Instance,
            configuration,
            resolver,
            domainStore,
            PaymentTestDoubles.DisabledRecovery())
        {
            LazyServiceProvider = LazyProvider(tenantId)
        };
    }

    private static AdminPaymentAppService AdminPaymentService(
        ISufiPaymentProviderRegistry registry,
        Guid? tenantId,
        IPaymentRequestRepository payments,
        IGatewayConfigRepository gateways)
    {
        return new AdminPaymentAppService(
            payments,
            gateways,
            registry,
            new StubProtector(),
            SimpleGuidGenerator.Instance)
        {
            LazyServiceProvider = LazyProvider(tenantId)
        };
    }

    private static PaymentAppService PaymentService(
        ISufiPaymentProviderRegistry registry,
        Guid? tenantId,
        IConfiguration configuration,
        IGatewayConfigRepository gateways)
    {
        var resolver = Substitute.For<IPaymentPublicBaseUrlResolver>();
        resolver.ResolveAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns("https://pay.example");

        return new PaymentAppService(
            Substitute.For<IPaymentRequestRepository>(),
            gateways,
            TrackingNumbers(),
            registry,
            new StubProtector(),
            SimpleGuidGenerator.Instance,
            configuration,
            resolver,
            PaymentTestDoubles.DisabledRecovery())
        {
            LazyServiceProvider = LazyProvider(tenantId)
        };
    }

    private static IPaymentTrackingNumberProvider TrackingNumbers()
    {
        var provider = Substitute.For<IPaymentTrackingNumberProvider>();
        provider.GetNextAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(5001);
        return provider;
    }

    private static ILocalEventBus LocalEvents()
    {
        var bus = Substitute.For<ILocalEventBus>();
        bus.PublishAsync(Arg.Any<ETOs.PaymentFailedEto>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        return bus;
    }

    private static PaymentCallbackAppService CallbackService(
        ISufiPaymentProviderRegistry registry,
        IPaymentRequestRepository payments,
        IGatewayConfigRepository gateways)
    {
        return new PaymentCallbackAppService(
            payments,
            gateways,
            registry,
            new StubProtector(),
            SimpleGuidGenerator.Instance,
            new PaymentVerificationLock(new WaitingLock()),
            LocalEvents(),
            Substitute.For<ILogger<PaymentCallbackAppService>>())
        {
            LazyServiceProvider = LazyProvider(null)
        };
    }

    private static AbpLazyServiceProvider LazyProvider(Guid? tenantId)
    {
        var services = new ServiceCollection();

        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns(tenantId);
        services.AddSingleton(currentTenant);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(Guid.NewGuid());
        services.AddSingleton(currentUser);

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 10, 11, 12, 0, 0, DateTimeKind.Utc));
        services.AddSingleton(clock);

        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(Substitute.For<IStringLocalizerFactory>());

        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }

    private sealed class StubProtector : IGatewayParameterProtector
    {
        public IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters) => parameters;

        public IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> parameters) => parameters;
    }

    private sealed class StubProvider(string key) : ISufiPaymentProvider
    {
        public string Key => key;

        public Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentRequestResult(
                true,
                $"reference-{context.PaymentRequestId:N}",
                GatewayTransport.Redirect($"https://pay.example/{context.PaymentRequestId:N}"),
                "OK",
                "Ready"));
        }

        public Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentVerifyResult(
                true,
                context.Amount,
                $"provider-{context.PaymentRequestId:N}",
                "OK",
                "Approved"));
        }

        public Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentRefundResult(
                true,
                context.Amount,
                $"refund-{context.PaymentRequestId:N}",
                "OK",
                "Refunded"));
        }
    }

    private sealed class WaitingLock : IAbpDistributedLock
    {
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        public async Task<IAbpDistributedLockHandle?> TryAcquireAsync(
            string name,
            TimeSpan timeout = default,
            CancellationToken cancellationToken = default)
        {
            if (!await _semaphore.WaitAsync(timeout == default ? TimeSpan.FromSeconds(5) : timeout, cancellationToken))
            {
                return null;
            }

            return new Handle(_semaphore);
        }

        private sealed class Handle(SemaphoreSlim semaphore) : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync()
            {
                semaphore.Release();
                return ValueTask.CompletedTask;
            }
        }
    }
}
