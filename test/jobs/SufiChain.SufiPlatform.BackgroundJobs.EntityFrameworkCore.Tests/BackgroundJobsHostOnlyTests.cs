using SufiChain.SufiPlatform.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.BackgroundJobs;

public class BackgroundJobsHostOnlyTests
{
    [Fact]
    public void Menu_skips_tenant_circuits()
    {
        var menu = SourceTree.ReadPlatform(
            "modules/jobs/src/SufiChain.SufiPlatform.BackgroundJobs.Blazor/Menus/BackgroundJobsMenuContributor.cs");
        Assert.Contains("currentTenant?.Id.HasValue == true", menu, StringComparison.Ordinal);
        Assert.Contains("return Task.CompletedTask", menu, StringComparison.Ordinal);
    }

    [Fact]
    public void Page_sends_tenant_admins_to_access_denied()
    {
        var page = SourceTree.ReadPlatform(
            "modules/jobs/src/SufiChain.SufiPlatform.BackgroundJobs.Blazor/Pages/BackgroundJobsManagement.razor.cs");
        Assert.Contains("CurrentTenant.Id.HasValue", page, StringComparison.Ordinal);
        Assert.Contains("/account/access-denied", page, StringComparison.Ordinal);
    }

    [Fact]
    public void App_service_refuses_tenant_scope()
    {
        var code = SourceTree.ReadPlatform(
            "modules/jobs/src/SufiChain.SufiPlatform.BackgroundJobs.Application/BackgroundJobAppService.cs");
        Assert.Contains("EnsureHost()", code, StringComparison.Ordinal);
        Assert.Contains("AbpAuthorizationException", code, StringComparison.Ordinal);
        Assert.DoesNotContain("throw new AbpAuthorizationException(\"HostAdminRequirement\")", code, StringComparison.Ordinal);
    }
}
