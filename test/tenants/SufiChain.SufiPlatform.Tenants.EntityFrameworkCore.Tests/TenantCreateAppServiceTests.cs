using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Shouldly;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Permissions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tenants.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.Tenants;

public class TenantCreateAppServiceTests : TenantCreateAppServiceTestBase
{
    [Fact]
    public async Task CreateAsync_Persists_The_Tenant_And_Duplicate_Name_Is_A_Business_Error()
    {
        var service = GetRequiredService<ITenantAppService>();
        var created = await service.CreateAsync(new TenantCreateDto
        {
            Name = "Acme",
            AdminEmailAddress = "admin@acme.test",
            AdminPassword = "1q2w3E*"
        });

        created.Id.ShouldNotBe(Guid.Empty);
        created.Name.ShouldBe("Acme");
        created.IsActive.ShouldBeTrue();

        using (GetRequiredService<ICurrentTenant>().Change(created.Id))
        {
            var admin = await GetRequiredService<IIdentityUserRepository>()
                .FindByNormalizedUserNameAsync("ADMIN");
            admin.ShouldNotBeNull();
            admin.TenantId.ShouldBe(created.Id);
            admin.Email.ShouldBe("admin@acme.test");
        }

        var duplicate = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => service.CreateAsync(new TenantCreateDto
        {
            Name = "Acme",
            AdminEmailAddress = "other@acme.test",
            AdminPassword = "1q2w3E*"
        }));
        duplicate.Code.ShouldBe(TenantsErrorCodes.DuplicateTenantName);
    }
}

public abstract class TenantCreateAppServiceTestBase : AbpIntegratedTest<TenantCreateSqliteTestModule>, IAsyncLifetime
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    public async Task InitializeAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var tenants = await GetRequiredService<IDbContextProvider<TenantsDbContext>>().GetDbContextAsync();
        await tenants.Database.EnsureCreatedAsync();
        // EnsureCreated stops once any context has created the database, so the identity tables
        // are created explicitly on that same database.
        var identity = await GetRequiredService<IDbContextProvider<SufiIdentityDbContext>>().GetDbContextAsync();
        identity.GetService<IRelationalDatabaseCreator>().CreateTables();
        var permissions = await GetRequiredService<IDbContextProvider<PermissionsDbContext>>().GetDbContextAsync();
        permissions.GetService<IRelationalDatabaseCreator>().CreateTables();
        await uow.CompleteAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}
