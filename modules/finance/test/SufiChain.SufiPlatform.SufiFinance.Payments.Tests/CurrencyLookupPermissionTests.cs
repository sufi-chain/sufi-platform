using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using PaymentsModule = SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// sufi-chain#483: the currency picker's lookup, through ABP's authorization interceptor. A signed-in user needs
/// SufiFinance.Currencies or SufiFinance.ExchangeRates (the exchange-rates module adds its view permission);
/// anonymous callers and users with neither are refused.
/// </summary>
public class CurrencyLookupPermissionTests : AbpIntegratedTest<CurrencyLookupTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) => options.UseAutofac();

    private TestPermissionChecker Permissions => GetRequiredService<TestPermissionChecker>();
    private ISufiFinanceCurrencyLookupAppService Lookup => GetRequiredService<ISufiFinanceCurrencyLookupAppService>();

    [Fact]
    public async Task An_exchange_rate_viewer_without_the_currencies_permission_gets_active_currencies_by_code()
    {
        Permissions.Grant(SufiFinanceExchangeRatesPermissions.Default);

        using (SignIn())
        {
            var result = await Lookup.GetActiveListAsync();
            result.Items.Select(item => item.Code).ShouldBe(["EUR", "USD"]);
        }
    }

    [Fact]
    public async Task A_currencies_viewer_gets_the_list_too()
    {
        Permissions.Grant(SufiFinancePermissions.Currencies.Default);

        using (SignIn())
        {
            (await Lookup.GetActiveListAsync()).Items.Count.ShouldBe(2);
        }
    }

    [Fact]
    public async Task CurrencyLookup_InvoicingViewOnly_ReturnsActiveCurrencies()
    {
        Permissions.Grant(SufiFinanceInvoicingPermissions.Default);

        using (SignIn())
        {
            var result = await Lookup.GetActiveListAsync();
            result.Items.Select(item => item.Code).ShouldBe(["EUR", "USD"]);
            result.Items.ShouldAllBe(item => item.IsActive);
        }
    }

    [Fact]
    public async Task CurrencyLookup_NoFinancePermission_Throws()
    {
        using (SignIn())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Lookup.GetActiveListAsync());
        }
    }

    [Fact]
    public async Task A_signed_in_user_with_neither_permission_is_refused()
    {
        using (SignIn())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Lookup.GetActiveListAsync());
        }
    }

    [Fact]
    public async Task An_anonymous_caller_is_refused_even_with_the_permission_granted()
    {
        Permissions.Grant(SufiFinanceExchangeRatesPermissions.Default, SufiFinancePermissions.Currencies.Default);

        await Should.ThrowAsync<AbpAuthorizationException>(() => Lookup.GetActiveListAsync());
    }

    private IDisposable SignIn() =>
        GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString())], "Test")));
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiFinanceExchangeRatesApplicationContractsModule),
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(PaymentsModule.SufiFinancePaymentsApplicationContractsModule),
    typeof(SufiFinanceWalletsApplicationContractsModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule))]
// Load the SufiFinance application assembly without its module, as ExchangeRatesSqliteTestModule does, so the lookup
// service is registered conventionally with ABP's authorization interceptor and property injection.
[AdditionalAssembly(typeof(SufiFinanceCurrencyLookupAppService))]
public class CurrencyLookupTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<TestPermissionChecker>();
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(sp => sp.GetRequiredService<TestPermissionChecker>()));

        var repository = Substitute.For<ISufiFinanceCurrencyRepository>();
        repository.GetListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<Currency>
            {
                new(Guid.NewGuid(), null, "USD", "US Dollar", "$", 2),
                new(Guid.NewGuid(), null, "IRR", "Rial", "IRR", 0, isActive: false),
                new(Guid.NewGuid(), null, "EUR", "Euro", "EUR", 2),
            });
        context.Services.AddSingleton(repository);

        // Same lines as the exchange-rate, invoicing, payments, and wallets application modules.
        Configure<SufiFinanceCurrencyLookupOptions>(options =>
        {
            options.ReadPermissions.Add(SufiFinanceExchangeRatesPermissions.Default);
            options.ReadPermissions.Add(SufiFinanceInvoicingPermissions.Default);
            options.ReadPermissions.Add(SufiFinancePaymentsPermissions.Default);
            options.ReadPermissions.Add(SufiFinanceWalletsPermissions.Default);
        });
    }
}