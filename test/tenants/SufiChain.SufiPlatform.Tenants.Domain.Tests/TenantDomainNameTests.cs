using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Tenants;

public class TenantDomainNameTests
{
    [Fact]
    public void NormalizeHost_Should_Return_A_Dns_Host()
    {
        TenantDomainName.NormalizeHost("Shop.Example.com").ShouldBe("shop.example.com");
    }

    [Fact]
    public void NormalizeHost_Should_Reject_An_Empty_Or_Invalid_Host()
    {
        Should.Throw<Volo.Abp.BusinessException>(() => TenantDomainName.NormalizeHost(" "))
            .Code.ShouldBe(TenantsErrorCodes.InvalidDomainHost);
        Should.Throw<Volo.Abp.BusinessException>(() => TenantDomainName.NormalizeHost("https://example.com"))
            .Code.ShouldBe(TenantsErrorCodes.InvalidDomainHost);
    }
}
