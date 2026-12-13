using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Tests;

public class EmailFromDisplayNameTests
{
    [Fact]
    public void ChatEmail_FromDisplayName_UsesTenantName()
    {
        EmailFromDisplayName.Resolve("Application", null, "Northwind", "Host Brand")
            .ShouldBe("Northwind");
    }

    [Fact]
    public void HostFallsBackToBrandingName()
    {
        EmailFromDisplayName.Resolve("Application", null, null, "Host Brand")
            .ShouldBe("Host Brand");
    }

    [Fact]
    public void NeverApplication()
    {
        EmailFromDisplayName.Resolve("Application", "Application", null, null)
            .ShouldBe(EmailFromDisplayName.ProductName);
        EmailFromDisplayName.Resolve(null, null, null, null)
            .ShouldBe(EmailFromDisplayName.ProductName);
    }

    [Fact]
    public void StoredCustomName_Wins()
    {
        EmailFromDisplayName.Resolve("Acme Desk", "Tenant App", "Tenant", "Host")
            .ShouldBe("Acme Desk");
    }

    [Fact]
    public async Task TenantAppName_BeatsTenantName_AndHostBranding()
    {
        var tenantId = Guid.NewGuid();
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);
        tenant.Name.Returns("Northwind");
        var settings = Substitute.For<ISettingManager>();
        settings.GetOrNullForTenantAsync(EmailFromDisplayName.BrandingAppName, tenantId, false)
            .Returns("Tenant App");
        settings.GetOrNullAsync(EmailFromDisplayName.BrandingAppName, null, true)
            .Returns("Host Brand");

        var name = await EmailFromDisplayName.ResolveAsync("Application", tenant, settings);

        name.ShouldBe("Tenant App");
        name.ShouldNotBe("Application");
    }
}
