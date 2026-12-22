using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SufiChain.SufiPlatform.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Xunit;
using AbpPermissionDefinitionContext = Volo.Abp.Authorization.Permissions.PermissionDefinitionContext;
using SufiRolePermissionValueProvider = SufiChain.SufiPlatform.Authorization.Permissions.RolePermissionValueProvider;
using SufiUserPermissionValueProvider = SufiChain.SufiPlatform.Authorization.Permissions.UserPermissionValueProvider;

namespace SufiChain.SufiPlatform.Authorization.Tests;

public class PermissionDefinitionWrapperTests
{
    [Fact]
    public void AddPermission_forwards_host_only_multi_tenancy_side()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test").AddPermission("Test.Host", multiTenancySide: MultiTenancySides.Host);

        abpContext.GetPermissionOrNull("Test.Host").ShouldNotBeNull()
            .MultiTenancySide.ShouldBe(MultiTenancySides.Host);
    }

    [Fact]
    public void AddChild_forwards_host_only_multi_tenancy_side()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test")
            .AddPermission("Test.Parent")
            .AddChild("Test.Child", multiTenancySide: MultiTenancySides.Host);

        abpContext.GetPermissionOrNull("Test.Child").ShouldNotBeNull()
            .MultiTenancySide.ShouldBe(MultiTenancySides.Host);
    }

    [Fact]
    public void WithProviders_restricts_the_underlying_permission()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test")
            .AddPermission("Test.Lookup")
            .WithProviders(SufiRolePermissionValueProvider.ProviderName, SufiUserPermissionValueProvider.ProviderName);

        abpContext.GetPermissionOrNull("Test.Lookup").ShouldNotBeNull()
            .Providers.ShouldBe([SufiRolePermissionValueProvider.ProviderName, SufiUserPermissionValueProvider.ProviderName]);
    }

    [Fact]
    public void Provider_name_constants_match_abp()
    {
        SufiRolePermissionValueProvider.ProviderName.ShouldBe(Volo.Abp.Authorization.Permissions.RolePermissionValueProvider.ProviderName);
        SufiUserPermissionValueProvider.ProviderName.ShouldBe(Volo.Abp.Authorization.Permissions.UserPermissionValueProvider.ProviderName);
    }

    [Fact]
    public void AddPermission_defaults_to_both_multi_tenancy_sides()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test").AddPermission("Test.Both");

        abpContext.GetPermissionOrNull("Test.Both").ShouldNotBeNull()
            .MultiTenancySide.ShouldBe(MultiTenancySides.Both);
    }

    [Fact]
    public void AddPermission_can_disable_a_permission()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test").AddPermission("Test.Disabled", isEnabled: false);

        abpContext.GetPermissionOrNull("Test.Disabled").ShouldNotBeNull()
            .IsEnabled.ShouldBeFalse();
    }

    [Fact]
    public void GetGroup_and_GetPermissionOrNull_return_wrappers_over_the_abp_definitions()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test").AddPermission("Test.Lookup");

        adapter.GetGroup("Test").GetPermissionOrNull("Test.Lookup").ShouldNotBeNull();
        adapter.GetPermissionOrNull("Test.Lookup").ShouldNotBeNull();
        adapter.GetGroupOrNull("Missing").ShouldBeNull();
        adapter.GetPermissionOrNull("Missing").ShouldBeNull();
    }

    [Fact]
    public void RemoveGroup_removes_the_underlying_abp_group()
    {
        var abpContext = CreateContext();
        var adapter = new PermissionDefinitionContextAdapter(abpContext);

        adapter.AddGroup("Test").AddPermission("Test.Lookup");
        adapter.RemoveGroup("Test");

        adapter.GetGroupOrNull("Test").ShouldBeNull();
        abpContext.GetPermissionOrNull("Test.Lookup").ShouldBeNull();
    }

    [Fact]
    public void Authorization_module_depends_on_abp_authorization_and_features()
    {
        var dependsOn = typeof(SufiAuthorizationModule)
            .GetCustomAttributes(typeof(Volo.Abp.Modularity.DependsOnAttribute), inherit: false)
            .Cast<Volo.Abp.Modularity.DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(Volo.Abp.Authorization.AbpAuthorizationModule));
        dependsOn.ShouldContain(typeof(Volo.Abp.Features.AbpFeaturesModule));
    }

    private static AbpPermissionDefinitionContext CreateContext()
    {
        return new AbpPermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
    }
}
