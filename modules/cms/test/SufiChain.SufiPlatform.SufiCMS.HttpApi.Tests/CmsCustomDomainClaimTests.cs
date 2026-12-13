using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsCustomDomainClaimTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void Unique_host_index_covers_verified_rows_only()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiCMS();
        var entity = builder.Model.FindEntityType(typeof(CmsCustomDomain));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique && candidate.Properties.Select(property => property.Name).SequenceEqual(new[] { "Host" }));
        index.GetFilter().ShouldBe("[IsDeleted] = 0 AND [Status] = 1");
    }

    [Fact]
    public async Task Pending_claim_does_not_block_another_tenant()
    {
        var repository = Substitute.For<ICmsCustomDomainRepository>();
        repository.FindByTenantAndHostAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((CmsCustomDomain?)null);
        repository.InsertAsync(Arg.Any<CmsCustomDomain>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<CmsCustomDomain>());
        var currentTenant = Substitute.For<ICurrentTenant>();
        var service = CreateService(repository, currentTenant);

        currentTenant.Id.Returns(TenantA);
        var first = await service.AddAsync(new AddCmsCustomDomainDto { Host = "shop.example.com" });
        currentTenant.Id.Returns(TenantB);
        var second = await service.AddAsync(new AddCmsCustomDomainDto { Host = "shop.example.com" });

        first.Host.ShouldBe("shop.example.com");
        first.Status.ShouldBe(CmsCustomDomainStatus.Pending);
        second.Host.ShouldBe("shop.example.com");
        second.Status.ShouldBe(CmsCustomDomainStatus.Pending);
        await repository.DidNotReceive()
            .FindVerifiedByHostAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Verify_fails_when_another_tenant_already_verified_the_host()
    {
        const string host = "shop.example.com";
        var owner = new CmsCustomDomain(Guid.NewGuid(), TenantA, host, "owner-token");
        owner.MarkVerified(new DateTime(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc));
        var claimant = new CmsCustomDomain(Guid.NewGuid(), TenantB, host, "claimant-token");
        var repository = Substitute.For<ICmsCustomDomainRepository>();
        repository.FindAsync(claimant.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(claimant);
        repository.FindVerifiedByHostAsync(host, Arg.Any<CancellationToken>()).Returns(owner);
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns(TenantB);
        var service = CreateService(repository, currentTenant);

        var error = await Should.ThrowAsync<BusinessException>(() => service.VerifyAsync(claimant.Id));

        error.Code.ShouldBe(CMSErrorCodes.CustomDomainDuplicate);
        await repository.DidNotReceive()
            .UpdateAsync(Arg.Any<CmsCustomDomain>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    private static CmsCustomDomainAppService CreateService(ICmsCustomDomainRepository repository, ICurrentTenant currentTenant)
    {
        var services = new ServiceCollection();
        services.AddSingleton(currentTenant);
        return new CmsCustomDomainAppService(
            repository,
            Substitute.For<ICmsDnsTxtLookup>(),
            Substitute.For<ICmsPublicHostGate>(),
            Options.Create(new CmsPublicHostOptions()))
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
    }
}
