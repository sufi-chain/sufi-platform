using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class GatewayCallbackOriginTests
{
    private const string ZarinPal = "Shaparak.ZarinPal";
    private static readonly Guid TenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task Host_callback_origin_comes_from_resolver()
    {
        var resolver = Substitute.For<IPaymentPublicBaseUrlResolver>();
        resolver.ResolveAsync(null, Arg.Any<CancellationToken>()).Returns("https://console.example");
        var domainStore = Substitute.For<ITenantDomainStore>();
        var service = CreateService(null, resolver, domainStore);

        var origin = await service.GetCallbackOriginAsync(ZarinPal);

        origin.Origin.ShouldBe("https://console.example");
        origin.SampleCallbackUrl.ShouldBe(
            "https://console.example/api/finance/payments/callback/Shaparak.ZarinPal/…");
        origin.UsesVerifiedDomain.ShouldBeTrue();
    }

    [Fact]
    public async Task Tenant_with_verified_domain_uses_that_origin()
    {
        var resolver = Substitute.For<IPaymentPublicBaseUrlResolver>();
        resolver.ResolveAsync(TenantId, Arg.Any<CancellationToken>()).Returns("https://shop.example");
        var domainStore = Substitute.For<ITenantDomainStore>();
        domainStore.FindPrimaryHostAsync(TenantId).Returns("shop.example");
        var service = CreateService(TenantId, resolver, domainStore);

        var origin = await service.GetCallbackOriginAsync(ZarinPal);

        origin.Origin.ShouldBe("https://shop.example");
        origin.SampleCallbackUrl.ShouldStartWith("https://shop.example/api/finance/payments/callback/");
        origin.UsesVerifiedDomain.ShouldBeTrue();
    }

    [Fact]
    public async Task Tenant_without_verified_domain_shows_hint()
    {
        var resolver = Substitute.For<IPaymentPublicBaseUrlResolver>();
        resolver.ResolveAsync(TenantId, Arg.Any<CancellationToken>()).Returns("https://console.example");
        var domainStore = Substitute.For<ITenantDomainStore>();
        domainStore.FindPrimaryHostAsync(TenantId).Returns((string?)null);
        var service = CreateService(TenantId, resolver, domainStore);

        var origin = await service.GetCallbackOriginAsync(ZarinPal);

        origin.Origin.ShouldBe("https://console.example");
        origin.UsesVerifiedDomain.ShouldBeFalse();
    }

    private static AdminGatewayConfigAppService CreateService(
        Guid? tenantId,
        IPaymentPublicBaseUrlResolver resolver,
        ITenantDomainStore domainStore)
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
            [new StubProvider()],
            Options.Create(options),
            configuration);

        return new AdminGatewayConfigAppService(
            Substitute.For<IGatewayConfigRepository>(),
            registry,
            new PassthroughProtector(),
            SimpleGuidGenerator.Instance,
            configuration,
            resolver,
            domainStore,
            PaymentTestDoubles.DisabledRecovery())
        {
            LazyServiceProvider = LazyProvider(tenantId)
        };
    }

    private static AbpLazyServiceProvider LazyProvider(Guid? tenantId)
    {
        var services = new ServiceCollection();
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns(tenantId);
        services.AddSingleton(currentTenant);
        services.AddSingleton(Substitute.For<ICurrentUser>());
        services.AddSingleton(Substitute.For<IClock>());
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(Substitute.For<IStringLocalizerFactory>());
        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }

    private sealed class StubProvider : ISufiPaymentProvider
    {
        public string Key => ZarinPal;

        public Task<PaymentRequestResult> RequestAsync(PaymentProviderContext context, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PaymentVerifyResult> VerifyAsync(PaymentCallbackContext context, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PaymentRefundResult> RefundAsync(PaymentRefundContext context, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class PassthroughProtector : IGatewayParameterProtector
    {
        public IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters) => parameters;
        public IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> parameters) => parameters;
    }
}
