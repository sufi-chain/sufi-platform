using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.EventBus.Distributed;
using Xunit;

namespace SufiChain.SufiPlatform.Tenants;

public class TenantListQueryTests
{
    [Fact]
    public void GetList_is_still_rejected_without_the_tenant_permission()
    {
        var policies = typeof(TenantAppService)
            .GetCustomAttributes<AuthorizeAttribute>()
            .Concat(typeof(TenantAppService).GetMethod(nameof(TenantAppService.GetListAsync))!
                .GetCustomAttributes<AuthorizeAttribute>())
            .Select(attribute => attribute.Policy)
            .ToList();

        policies.ShouldContain(TenantsPermissions.Tenants.Default);
        policies.ShouldAllBe(policy => policy == TenantsPermissions.Tenants.Default);
    }

    [Fact]
    public async Task A_short_first_page_does_not_run_a_second_count_or_load_domains()
    {
        var repo = Substitute.For<ITenantRepository>();
        var page = new List<Tenant> { new(Guid.NewGuid(), "Acme", "ACME") };
        repo.GetListAsync(
                Arg.Any<string?>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string?>(),
                false,
                Arg.Any<CancellationToken>())
            .Returns(page);

        var result = await NewService(repo).GetListAsync(new GetTenantsInput
        {
            SkipCount = 0,
            MaxResultCount = 10
        });

        result.TotalCount.ShouldBe(1);
        result.Items.Single().Name.ShouldBe("Acme");
        result.Items.Single().Domains.ShouldBeEmpty();
        await repo.DidNotReceive().GetCountAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>());
        await repo.Received(1).GetListAsync(
            Arg.Any<string?>(),
            10,
            0,
            Arg.Any<string?>(),
            false,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_full_page_counts_once()
    {
        var repo = Substitute.For<ITenantRepository>();
        var page = Enumerable.Range(0, 10)
            .Select(index => new Tenant(Guid.NewGuid(), "T" + index, "T" + index))
            .ToList();
        repo.GetListAsync(
                Arg.Any<string?>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string?>(),
                false,
                Arg.Any<CancellationToken>())
            .Returns(page);
        repo.GetCountAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(24);

        var result = await NewService(repo).GetListAsync(new GetTenantsInput
        {
            SkipCount = 0,
            MaxResultCount = 10
        });

        result.TotalCount.ShouldBe(24);
        await repo.Received(1).GetCountAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Slow_list_threshold_is_one_second()
    {
        GridQueryTiming.IsSlow(999).ShouldBeFalse();
        GridQueryTiming.IsSlow(1000).ShouldBeTrue();
    }

    private static TenantAppService NewService(ITenantRepository repo) =>
        new(
            repo,
            Substitute.For<ITenantManager>(),
            Substitute.For<IDataSeeder>(),
            Substitute.For<IDistributedEventBus>(),
            new TenantDedicatedSchemaMigrator(repo, Array.Empty<ITenantSchemaMigrator>()));
}
