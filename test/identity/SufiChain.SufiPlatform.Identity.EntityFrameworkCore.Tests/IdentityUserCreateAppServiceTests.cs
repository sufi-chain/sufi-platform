using Microsoft.AspNetCore.Identity;
using Shouldly;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Identity.OrganizationUnits;
using SufiChain.SufiPlatform.Identity.OrganizationUnits.Dtos;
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

    [Fact]
    public async Task Role_search_returns_public_roles_only()
    {
        var roles = GetRequiredService<IIdentityRoleAppService>();
        var lookup = GetRequiredService<IIdentityRoleLookupAppService>();

        var publicRole = await roles.CreateAsync(new IdentityRoleCreateDto { Name = "public-editor", IsPublic = true });
        var privateRole = await roles.CreateAsync(new IdentityRoleCreateDto { Name = "private-editor", IsPublic = false });

        var result = await lookup.SearchAsync(new GetIdentityRolesInput
        {
            Filter = "editor",
            MaxResultCount = 20
        });

        result.Items.Select(role => role.Name).ShouldContain("public-editor");
        result.Items.Select(role => role.Name).ShouldNotContain("private-editor");
        (await lookup.GetAsync(privateRole.Id)).Name.ShouldBe("private-editor");
        (await lookup.GetAsync(publicRole.Id)).IsPublic.ShouldBeTrue();
    }

    [Fact]
    public async Task Organization_unit_search_returns_matching_labels()
    {
        var units = GetRequiredService<IOrganizationUnitAppService>();
        var lookup = GetRequiredService<IOrganizationUnitLookupAppService>();

        var created = await units.CreateAsync(new CreateOrganizationUnitDto { DisplayName = "Lookup Desk" });

        var matches = await lookup.SearchAsync("Lookup", 20);
        matches.Select(unit => unit.Id).ShouldContain(created.Id);
        matches.ShouldAllBe(unit => unit.MemberCount == 0 && unit.RoleCount == 0);

        var loaded = await lookup.GetAsync(created.Id);
        loaded.DisplayName.ShouldBe("Lookup Desk");
        loaded.Code.ShouldNotBeNullOrWhiteSpace();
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
