using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Dashboard.Providers;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.Dashboard;

public class SingleOrganizationDashboardStatsTests
{
    [Fact]
    public async Task Open_source_host_hides_the_saas_tile()
    {
        var provider = new SaasModuleStatsProvider(
            Substitute.For<IPermissionChecker>(),
            Substitute.For<IFeatureChecker>(),
            new SingleOrganizationDashboardSubscriptionInfoProvider());

        var stats = await provider.GetStatsAsync(DateTime.UtcNow.AddDays(-7), DateTime.UtcNow);

        stats.ShouldBeNull();
    }

    [Fact]
    public async Task Subscription_snapshot_is_single_organization_with_no_requests()
    {
        var info = await new SingleOrganizationDashboardSubscriptionInfoProvider().GetAsync();

        info.IsSingleOrganization.ShouldBeTrue();
        info.TotalTenantRequests.ShouldBe(0);
        info.StatusCounts.ShouldBeEmpty();
    }
}
