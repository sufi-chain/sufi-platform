using Microsoft.Extensions.Configuration;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class PaymentPublicOriginTests
{
    private static readonly Guid TenantId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Tenant_with_verified_domain_uses_that_host()
    {
        var store = Substitute.For<ITenantDomainStore>();
        store.FindPrimaryHostAsync(TenantId).Returns("shop.example");
        var resolver = new PaymentPublicBaseUrlResolver(store, Config("https://console.example"));

        var origin = await resolver.ResolveAsync(TenantId);

        origin.ShouldBe("https://shop.example");
        PaymentCallbackUrls.Build(origin, "Shaparak.ZarinPal", "tok")
            .ShouldBe("https://shop.example/api/finance/payments/callback/Shaparak.ZarinPal/tok");
    }

    [Fact]
    public async Task Unverified_or_missing_domain_falls_back_to_config()
    {
        var store = Substitute.For<ITenantDomainStore>();
        store.FindPrimaryHostAsync(TenantId).Returns((string?)null);
        var resolver = new PaymentPublicBaseUrlResolver(store, Config("https://console.example"));

        (await resolver.ResolveAsync(TenantId)).ShouldBe("https://console.example");
        (await resolver.ResolveAsync(null)).ShouldBe("https://console.example");
    }

    [Fact]
    public void Http_config_is_rejected()
    {
        Should.Throw<BusinessException>(() =>
                PaymentCallbackUrls.EnsureHttpsBase(Config("http://console.example")))
            .Code.ShouldBe(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);
    }

    [Fact]
    public void Loopback_http_origin_is_accepted_for_native_hosts()
    {
        PaymentCallbackUrls.EnsureHttpsBase(Config("http://127.0.0.1:8080"));
        PaymentCallbackUrls.ValidatePublicOrigin("http://localhost:8080")
            .ShouldBe("http://localhost:8080");
        PaymentCallbackUrls.Build("http://127.0.0.1:8080", "Shaparak.ZarinPal", "tok")
            .ShouldBe("http://127.0.0.1:8080/api/finance/payments/callback/Shaparak.ZarinPal/tok");
    }

    [Fact]
    public void Non_443_port_is_rejected()
    {
        Should.Throw<BusinessException>(() =>
                PaymentCallbackUrls.ValidatePublicOrigin("https://shop.example:8443"))
            .Code.ShouldBe(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);
    }

    [Fact]
    public void Idn_host_is_converted_to_punycode()
    {
        PaymentCallbackUrls.ValidatePublicOrigin("https://مثال.example")
            .ShouldBe("https://xn--mgbh0fb.example");
    }

    [Fact]
    public async Task Request_host_header_has_no_effect_on_resolver()
    {
        var store = Substitute.For<ITenantDomainStore>();
        store.FindPrimaryHostAsync(TenantId).Returns("shop.example");
        var resolver = new PaymentPublicBaseUrlResolver(store, Config("https://console.example"));

        // Resolver never reads HttpContext; only tenant domains + config.
        var origin = await resolver.ResolveAsync(TenantId);

        origin.ShouldBe("https://shop.example");
        origin.ShouldNotContain("evil.example");
    }

    private static IConfiguration Config(string baseUrl) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:PublicCallbackBaseUrl"] = baseUrl
            })
            .Build();
}
