using Microsoft.AspNetCore.Identity;
using Shouldly;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.Identity;

/// <summary>
/// QA V300: Console Identity &gt; Users &gt; New user saves a policy-compliant password
/// through the admin app service. Self-registration is a different path.
/// </summary>
public class IdentityUserCreateAppServiceTests : IdentityUserCreateAppServiceTestBase
{
    [Fact]
    public async Task CreateAsync_WithPasswordAndRole_PersistsTheUser()
    {
        var roles = GetRequiredService<IIdentityRoleAppService>();
        await roles.CreateAsync(new IdentityRoleCreateDto { Name = "editor", IsPublic = true });

        var users = GetRequiredService<IIdentityUserAppService>();
        var created = await users.CreateAsync(new IdentityUserCreateDto
        {
            UserName = "ada",
            Name = "Ada",
            Surname = "Lovelace",
            Email = "ada+news@example.com",
            Password = "Abc12!x",
            PhoneNumber = "09120000000",
            IsActive = true,
            LockoutEnabled = true,
            RoleNames = ["editor"]
        });

        created.Id.ShouldNotBe(Guid.Empty);
        created.UserName.ShouldBe("ada");
        created.Email.ShouldBe("ada+news@example.com");
        created.PhoneNumber.ShouldBe("09120000000");
        created.IsActive.ShouldBeTrue();

        var stored = await GetRequiredService<IIdentityUserRepository>().GetAsync(created.Id);
        stored.Email.ShouldBe("ada+news@example.com");
        stored.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        new PasswordHasher<IdentityUser>()
            .VerifyHashedPassword(stored, stored.PasswordHash, "Abc12!x")
            .ShouldBe(PasswordVerificationResult.Success);
        (await GetRequiredService<IIdentityUserRepository>().GetRoleNamesAsync(stored.Id))
            .ShouldContain("editor");
    }
}

public abstract class IdentityUserCreateAppServiceTestBase : AbpIntegratedTest<IdentityUserCreateSqliteTestModule>, IAsyncLifetime
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    public async Task InitializeAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var identity = await GetRequiredService<IDbContextProvider<SufiIdentityDbContext>>().GetDbContextAsync();
        await identity.Database.EnsureCreatedAsync();
        await uow.CompleteAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}
