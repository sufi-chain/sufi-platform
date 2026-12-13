using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// sufi-chain#483: exchange rates are tenant-scoped. Viewing needs View; every write needs ManageRates or
/// ManageProviders; all permissions stay available to tenants.
/// </summary>
public class ExchangeRatePermissionTests
{
    private static readonly string[] All =
    [
        SufiFinanceExchangeRatesPermissions.Default,
        SufiFinanceExchangeRatesPermissions.Admin,
        SufiFinanceExchangeRatesPermissions.ManageRates,
        SufiFinanceExchangeRatesPermissions.ManageProviders
    ];

    [Fact]
    public void Every_exchange_rate_permission_is_available_to_tenants_and_host()
    {
        var context = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new SufiFinanceExchangeRatesPermissionDefinitionProvider().Define(context);

        foreach (var name in All)
        {
            var permission = context.GetPermissionOrNull(name);
            permission.ShouldNotBeNull(name);
            permission.MultiTenancySide.ShouldBe(MultiTenancySides.Both, name);
        }
    }

    [Theory]
    [InlineData(typeof(ExchangeRateAppService))]
    [InlineData(typeof(AdminExchangeRateAppService))]
    [InlineData(typeof(ProviderConfigurationAppService))]
    public void Each_service_needs_the_view_permission(Type serviceType)
    {
        Policies(serviceType).ShouldContain(SufiFinanceExchangeRatesPermissions.Default);
    }

    [Theory]
    [InlineData(typeof(AdminExchangeRateAppService), nameof(AdminExchangeRateAppService.CreateManualAsync), SufiFinanceExchangeRatesPermissions.ManageRates)]
    [InlineData(typeof(AdminExchangeRateAppService), nameof(AdminExchangeRateAppService.RefreshAsync), SufiFinanceExchangeRatesPermissions.ManageRates)]
    [InlineData(typeof(ProviderConfigurationAppService), nameof(ProviderConfigurationAppService.CreateAsync), SufiFinanceExchangeRatesPermissions.ManageProviders)]
    [InlineData(typeof(ProviderConfigurationAppService), nameof(ProviderConfigurationAppService.UpdateAsync), SufiFinanceExchangeRatesPermissions.ManageProviders)]
    [InlineData(typeof(ProviderConfigurationAppService), nameof(ProviderConfigurationAppService.TestAsync), SufiFinanceExchangeRatesPermissions.ManageProviders)]
    [InlineData(typeof(ProviderConfigurationAppService), nameof(ProviderConfigurationAppService.RefreshAsync), SufiFinanceExchangeRatesPermissions.ManageProviders)]
    public void Each_write_needs_its_manage_permission(Type serviceType, string method, string permission)
    {
        Policies(serviceType.GetMethod(method)!).ShouldContain(permission);
    }

    [Theory]
    [InlineData(typeof(AdminExchangeRateAppService))]
    [InlineData(typeof(ProviderConfigurationAppService))]
    public void Listing_needs_only_the_view_permission(Type serviceType)
    {
        Policies(serviceType.GetMethod("GetListAsync")!).ShouldBeEmpty();
    }

    [Fact]
    public void Every_public_action_is_either_a_list_or_manage_gated()
    {
        string[] manage = [SufiFinanceExchangeRatesPermissions.ManageRates, SufiFinanceExchangeRatesPermissions.ManageProviders];
        foreach (var type in new[] { typeof(AdminExchangeRateAppService), typeof(ProviderConfigurationAppService) })
        {
            foreach (var action in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                         .Where(m => typeof(Task).IsAssignableFrom(m.ReturnType) && m.Name != "GetListAsync"))
            {
                Policies(action).Any(manage.Contains).ShouldBeTrue($"{type.Name}.{action.Name} must need a manage permission");
            }
        }
    }

    [Fact]
    public void Admin_page_and_menu_need_view_and_each_write_button_is_manage_gated()
    {
        var blazor = "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor/";
        var razor = File.ReadAllText(FindRepoFile(blazor + "Pages/Admin/ExchangeRates.razor"));
        razor.ShouldContain("@attribute [Authorize(Policy = SufiFinanceExchangeRatesPermissions.Default)]");
        razor.ShouldContain("else if (!_canView)");
        razor.IndexOf("_canView", StringComparison.Ordinal)
            .ShouldBeLessThan(razor.IndexOf("ItemsProvider=", StringComparison.Ordinal));

        // sufi-chain#408 (QA 408-1): the rates grid must show when the manual rate was last updated.
        razor.ShouldContain(
            "<SbColumn TItem=\"ExchangeRateDto\" Field=\"ObservedAt\" Title=\"@L[\"ExchangeRates:LastUpdated\"]\" Filterable=\"true\" Sortable=\"true\"/>");

        foreach (var (action, permission) in new[]
                 {
                     ("OpenManualAsync", "ManageRates"), ("RefreshAllAsync", "ManageRates"),
                     ("OpenProviderAsync", "ManageProviders"), ("EditProviderAsync", "ManageProviders"),
                     ("TestProviderAsync", "ManageProviders"), ("RefreshProviderAsync", "ManageProviders")
                 })
        {
            var line = razor.Split('\n').Single(l => l.Contains($"\"@{action}\"") || l.Contains($"=> {action}("));
            line.ShouldContain($"<AuthorizeView Policy=\"@SufiFinanceExchangeRatesPermissions.{permission}\">", customMessage: action);
        }

        var menu = File.ReadAllText(FindRepoFile(blazor + "Menus/SufiFinanceExchangeRatesMenuContributor.cs"));
        menu.ShouldNotContain("SufiFinanceExchangeRatesPermissions.Admin");
    }

    private static string[] Policies(MemberInfo member) =>
        member.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Select(a => a.Policy!).ToArray();

    private static string FindRepoFile(string relativePath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relativePath);
    }
}
