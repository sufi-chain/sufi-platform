using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Identity.PersonaRoles;
using SufiChain.SufiPlatform.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Volo.Abp.Threading;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.Identity.Domain.Tests.PersonaRoles;

public class PersonaRoleSeedTests
{
    [Fact]
    public void Catalog_has_five_core_roles_and_nineteen_pack_personas_with_valid_shape()
    {
        PersonaRoleCatalog.CoreRoleNames.ShouldBe(
        [
            "staff.front-desk",
            "staff.field",
            "staff.bookkeeper",
            "staff.editor",
            "staff.supervisor"
        ]);
        PersonaRoleCatalog.PackNames.ShouldBe(
        [
            "contractor",
            "repairshop",
            "propertymanager",
            "clinic",
            "agency",
            "retail"
        ]);

        var packRoles = PersonaRoleCatalog.PackNames.SelectMany(PersonaRoleCatalog.GetPackRoleNames).ToList();
        packRoles.Count.ShouldBe(19);

        var allRoles = PersonaRoleCatalog.CoreRoleNames.Concat(packRoles).ToList();
        allRoles.Distinct(StringComparer.Ordinal).Count().ShouldBe(24);

        foreach (var role in allRoles)
        {
            role.ShouldNotBeNullOrWhiteSpace();
            role.ShouldBe(role.ToLowerInvariant());

            var grants = PersonaRoleCatalog.GetPermissions(role);
            grants.ShouldNotBeEmpty();
            grants.Distinct(StringComparer.Ordinal).Count().ShouldBe(grants.Count);
            grants.ShouldAllBe(permission => !string.IsNullOrWhiteSpace(permission));
        }

        Should.Throw<KeyNotFoundException>(() => PersonaRoleCatalog.GetPermissions("staff.unknown"));
        Should.Throw<KeyNotFoundException>(() => PersonaRoleCatalog.GetPackRoleNames("salon"));
    }

    [Fact]
    public void Core_staff_grants_follow_the_approved_mapping()
    {
        PersonaRoleCatalog.GetPermissions("staff.front-desk").Count.ShouldBe(36);
        PersonaRoleCatalog.GetPermissions("staff.field").Count.ShouldBe(11);
        PersonaRoleCatalog.GetPermissions("staff.bookkeeper").Count.ShouldBe(12);
        PersonaRoleCatalog.GetPermissions("staff.editor").Count.ShouldBe(18);
        PersonaRoleCatalog.GetPermissions("staff.supervisor").Count.ShouldBe(42);

        var frontDesk = PersonaRoleCatalog.GetPermissions("staff.front-desk");
        frontDesk.ShouldContain("Chat.Inbox.Reply");
        frontDesk.ShouldContain("SufiHelpDesk.LiveChat.Sessions.View");
        frontDesk.ShouldContain("SufiHelpDesk.LiveChat.Handoff.TakeOver");
        frontDesk.ShouldNotContain("SufiHelpDesk.LiveChat.Sessions.Manage");

        var editor = PersonaRoleCatalog.GetPermissions("staff.editor");
        editor.ShouldContain("SufiCMS.Pages.Review");
        editor.ShouldContain("SufiCMS.Engagement.Moderate");
        editor.ShouldContain("SufiCMS.Media.Generate");
        editor.ShouldContain("SufiForms.Forms.Publish");

        var supervisor = PersonaRoleCatalog.GetPermissions("staff.supervisor");
        supervisor.ShouldContain("SufiFinance.Payments.Refund");
        supervisor.ShouldContain("SufiFinance.Payments.Reconcile");
        supervisor.ShouldContain("SufiCMS.Pages.Publish");
        supervisor.ShouldContain("SufiForms.Forms.Publish");
        supervisor.ShouldContain("SufiHelpDesk.KnowledgeBase.Articles.Publish");

        foreach (var role in PersonaRoleCatalog.CoreRoleNames)
        {
            var grants = PersonaRoleCatalog.GetPermissions(role);
            grants.ShouldNotContain("SufiHelpDesk.Projects.ViewAll");
            grants.ShouldNotContain("SufiHelpDesk.LiveChat.Sessions.Manage");
            grants.ShouldNotContain("SufiIdentity.Users");
            grants.ShouldNotContain("SufiIdentity.Roles");
            grants.ShouldNotContain("SufiIdentity.Settings");
        }
    }

    [Fact]
    public void LiveChat_operator_pack_personas_have_chat_reply_and_no_sessions_manage()
    {
        foreach (var role in new[]
                 {
                     "repairshop.service-advisor",
                     "propertymanager.leasing-agent",
                     "clinic.receptionist",
                     "retail.support-agent"
                 })
        {
            var grants = PersonaRoleCatalog.GetPermissions(role);
            grants.ShouldContain("Chat.Inbox.Reply");
            grants.ShouldNotContain("SufiHelpDesk.LiveChat.Sessions.Manage");
        }
    }

    [Fact]
    public void Settings_parse_array_and_csv_packs_and_remove_duplicates()
    {
        var fromArray = PersonaSeedSettings.FromConfiguration(BuildConfiguration(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = " Contractor ",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:0"] = "retail",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:1"] = "contractor",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:2"] = " Clinic ",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:3"] = "RETAIL"
        }));
        fromArray.SeedCoreStaffRoles.ShouldBeTrue();
        fromArray.BusinessPack.ShouldBe("contractor");
        fromArray.AdditionalPacks.ShouldBe(["retail", "contractor", "clinic"]);
        fromArray.GetSelectedPackNames().ShouldBe(["contractor", "retail", "clinic"]);

        var fromCsv = PersonaSeedSettings.FromConfiguration(BuildConfiguration(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:AdditionalPacks"] = " retail, clinic; RETAIL "
        }));
        fromCsv.SeedCoreStaffRoles.ShouldBeFalse();
        fromCsv.BusinessPack.ShouldBeEmpty();
        fromCsv.GetSelectedPackNames().ShouldBe(["retail", "clinic"]);
    }

    [Fact]
    public async Task Defaults_are_off_and_seed_nothing()
    {
        var sut = CreateSut(new Dictionary<string, string?>());

        await sut.Contributor.SeedAsync(new DataSeedContext());

        sut.Roles.ShouldBeEmpty();
        sut.GrantCalls.ShouldBeEmpty();
        await sut.Repository.DidNotReceive().InsertAsync(Arg.Any<IdentityRole>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Core_only_seeds_five_staff_roles_and_grants_their_permissions()
    {
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = ""
        });

        await sut.Contributor.SeedAsync(new DataSeedContext());

        sut.Roles.Select(role => role.Name).ShouldBe(PersonaRoleCatalog.CoreRoleNames);
        sut.Roles.ShouldAllBe(role => !role.IsStatic && !role.IsDefault && role.IsPublic && role.TenantId == null);

        sut.GrantCalls.Select(call => call.RoleName).ShouldBe(PersonaRoleCatalog.CoreRoleNames);
        foreach (var call in sut.GrantCalls)
        {
            call.ProviderName.ShouldBe("R");
            call.Permissions.ShouldBe(PersonaRoleCatalog.GetPermissions(call.RoleName));
            call.TenantId.ShouldBeNull();
        }

        var frontDesk = sut.GrantCalls.Single(call => call.RoleName == "staff.front-desk");
        frontDesk.Permissions.ShouldContain("Chat.Inbox.Reply");
        frontDesk.Permissions.ShouldNotContain("SufiHelpDesk.LiveChat.Sessions.Manage");
    }

    [Fact]
    public async Task Pack_layer_seeds_only_the_primary_and_additional_packs()
    {
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = "Contractor",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:0"] = "retail",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:1"] = "contractor",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:2"] = "retail"
        });

        await sut.Contributor.SeedAsync(new DataSeedContext());

        var expected = PersonaRoleCatalog.CoreRoleNames
            .Concat(PersonaRoleCatalog.GetPackRoleNames("contractor"))
            .Concat(PersonaRoleCatalog.GetPackRoleNames("retail"))
            .ToList();
        sut.Roles.Select(role => role.Name).ShouldBe(expected);
        sut.Roles.Count.ShouldBe(11);
        sut.GrantCalls.Select(call => call.RoleName).ShouldBe(expected);

        var allNames = sut.Roles.Select(role => role.Name).ToList();
        allNames.ShouldNotContain(role => role.StartsWith("repairshop.", StringComparison.Ordinal));
        allNames.ShouldNotContain(role => role.StartsWith("clinic.", StringComparison.Ordinal));
        allNames.ShouldNotContain(role => role.StartsWith("propertymanager.", StringComparison.Ordinal));
        allNames.ShouldNotContain(role => role.StartsWith("agency.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Pack_layer_can_run_with_core_roles_off_and_no_primary_pack()
    {
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "false",
            ["SufiIdentity:PersonaSeed:AdditionalPacks"] = "clinic"
        });

        await sut.Contributor.SeedAsync(new DataSeedContext());

        sut.Roles.Select(role => role.Name).ShouldBe(PersonaRoleCatalog.GetPackRoleNames("clinic"));
        sut.GrantCalls.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Seed_is_idempotent_additive_and_never_touches_admin_or_user()
    {
        var sut = CreateSut(
            new Dictionary<string, string?>
            {
                ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true",
                ["SufiIdentity:PersonaSeed:BusinessPack"] = "clinic"
            },
            existingRoleNames: ["admin", "user", "staff.field"]);
        var adminBefore = sut.Roles.Single(role => role.Name == "admin");
        var userBefore = sut.Roles.Single(role => role.Name == "user");

        await sut.Contributor.SeedAsync(new DataSeedContext());

        sut.Roles.Count.ShouldBe(10);
        sut.Roles.Count(role => role.Name == "staff.field").ShouldBe(1);
        sut.Roles.Count(role => role.Name == "staff.front-desk").ShouldBe(1);
        sut.Roles.Count(role => role.Name == "clinic.receptionist").ShouldBe(1);
        sut.GrantCalls.Count.ShouldBe(8);

        var insertsAfterFirstRun = sut.InsertCount;
        sut.GrantCalls.Clear();

        await sut.Contributor.SeedAsync(new DataSeedContext());

        sut.Roles.Count.ShouldBe(10);
        sut.InsertCount.ShouldBe(insertsAfterFirstRun);
        sut.GrantCalls.Count.ShouldBe(8);
        sut.GrantCalls.Select(call => call.RoleName).ShouldBe(
            PersonaRoleCatalog.CoreRoleNames.Concat(PersonaRoleCatalog.GetPackRoleNames("clinic")));
        sut.GrantCalls.Select(call => call.RoleName).ShouldNotContain("admin");
        sut.GrantCalls.Select(call => call.RoleName).ShouldNotContain("user");

        sut.Roles.Single(role => role.Name == "admin").ShouldBeSameAs(adminBefore);
        sut.Roles.Single(role => role.Name == "user").ShouldBeSameAs(userBefore);
        await sut.Repository.DidNotReceive().DeleteAsync(Arg.Any<IdentityRole>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await sut.Repository.DidNotReceive().UpdateAsync(Arg.Any<IdentityRole>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tenant_id_flows_to_created_roles_and_grants()
    {
        var tenantId = Guid.NewGuid();
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true"
        });

        await sut.Contributor.SeedAsync(new DataSeedContext(tenantId));

        sut.Roles.ShouldAllBe(role => role.TenantId == tenantId);
        sut.GrantCalls.ShouldAllBe(call => call.TenantId == tenantId);
    }

    [Theory]
    [InlineData("vehicles")]
    [InlineData("contractor.office-manager")]
    public async Task Invalid_business_pack_fails_before_writing_anything(string invalidPack)
    {
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = invalidPack
        });

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => sut.Contributor.SeedAsync(new DataSeedContext()));

        exception.Message.ShouldContain("BusinessPack");
        exception.Message.ShouldContain(invalidPack);
        exception.Message.ShouldContain("contractor");
        sut.Roles.ShouldBeEmpty();
        sut.GrantCalls.ShouldBeEmpty();
        sut.InsertCount.ShouldBe(0);
    }

    [Fact]
    public async Task Invalid_additional_pack_fails_before_writing_anything()
    {
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "true",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = "contractor",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:0"] = "salon"
        });

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => sut.Contributor.SeedAsync(new DataSeedContext()));

        exception.Message.ShouldContain("AdditionalPacks");
        exception.Message.ShouldContain("salon");
        sut.Roles.ShouldBeEmpty();
        sut.GrantCalls.ShouldBeEmpty();
        sut.InsertCount.ShouldBe(0);
    }

    [Fact]
    public async Task Invalid_core_flag_fails_before_writing_anything()
    {
        var sut = CreateSut(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "maybe"
        });

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => sut.Contributor.SeedAsync(new DataSeedContext()));

        exception.Message.ShouldContain("SeedCoreStaffRoles");
        sut.Roles.ShouldBeEmpty();
        sut.InsertCount.ShouldBe(0);
    }

    private static IConfiguration BuildConfiguration(IDictionary<string, string?> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static Sut CreateSut(IDictionary<string, string?> configValues, IEnumerable<string>? existingRoleNames = null)
    {
        var configuration = BuildConfiguration(configValues);
        var roles = new List<IdentityRole>();
        if (existingRoleNames != null)
        {
            roles.AddRange(existingRoleNames.Select(name => new IdentityRole(Guid.NewGuid(), name)));
        }

        var repository = Substitute.For<IIdentityRoleRepository>();
        repository.FindByNormalizedNameAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var normalized = callInfo.Arg<string>();
                return Task.FromResult(roles.FirstOrDefault(role => role.NormalizedName == normalized));
            });

        var insertCount = 0;
        repository.InsertAsync(Arg.Any<IdentityRole>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var role = callInfo.Arg<IdentityRole>();
                roles.Add(role);
                insertCount++;
                return Task.FromResult(role);
            });

        var normalizer = Substitute.For<ILookupNormalizer>();
        normalizer.NormalizeName(Arg.Any<string>())
            .Returns(callInfo => (callInfo.Arg<string>() ?? string.Empty).ToUpperInvariant());

        var cancellationTokenProvider = Substitute.For<ICancellationTokenProvider>();
        cancellationTokenProvider.Token.Returns(CancellationToken.None);

        var guidGenerator = Substitute.For<IGuidGenerator>();
        guidGenerator.Create().Returns(_ => Guid.NewGuid());

        var roleStore = new IdentityRoleStore(
            repository,
            guidGenerator,
            cancellationTokenProvider,
            Substitute.For<IUnitOfWorkManager>());
        var roleManager = new IdentityRoleManager(
            roleStore,
            repository,
            Array.Empty<IRoleValidator<IdentityRole>>(),
            normalizer,
            new IdentityErrorDescriber(),
            NullLogger<IdentityRoleManager>.Instance,
            cancellationTokenProvider);

        var grantCalls = new List<GrantCall>();
        var permissionDataSeeder = Substitute.For<IPermissionDataSeeder>();
        permissionDataSeeder
            .SeedAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<Guid?>())
            .Returns(callInfo =>
            {
                grantCalls.Add(new GrantCall(
                    callInfo.ArgAt<string>(0),
                    callInfo.ArgAt<string>(1),
                    callInfo.ArgAt<IEnumerable<string>>(2).ToArray(),
                    callInfo.ArgAt<Guid?>(3)));
                return Task.CompletedTask;
            });

        var contributor = new PersonaRoleDataSeedContributor(
            configuration,
            repository,
            roleManager,
            normalizer,
            permissionDataSeeder,
            guidGenerator);

        return new Sut(contributor, repository, roles, grantCalls, () => insertCount);
    }

    private sealed record Sut(
        PersonaRoleDataSeedContributor Contributor,
        IIdentityRoleRepository Repository,
        List<IdentityRole> Roles,
        List<GrantCall> GrantCalls,
        Func<int> InsertCounter)
    {
        public int InsertCount => InsertCounter();
    }

    private sealed record GrantCall(string ProviderName, string RoleName, string[] Permissions, Guid? TenantId);
}
