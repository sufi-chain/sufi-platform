using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// sufi-chain#483, end to end through ABP's authorization interceptor and the EF Core tenant filter (SQLite):
/// a tenant sees only its own rates and providers, and a view-only user is refused every write.
/// </summary>
public class ExchangeRateTenantScopeTests : AbpIntegratedTest<ExchangeRatesSqliteTestModule>
{
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-000000000483");
    private static readonly Guid TenantB = Guid.Parse("b0000000-0000-0000-0000-000000000483");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) => options.UseAutofac();

    private TestPermissionChecker Permissions => GetRequiredService<TestPermissionChecker>();
    private ICurrentTenant CurrentTenant => GetRequiredService<ICurrentTenant>();

    [Fact]
    public async Task A_tenant_sees_only_its_own_rates_and_providers()
    {
        Permissions.Grant(SufiFinanceExchangeRatesPermissions.Default, SufiFinanceExchangeRatesPermissions.ManageRates,
            SufiFinanceExchangeRatesPermissions.ManageProviders);

        await SeedAsync(null, "HST");
        await SeedAsync(TenantA, "AAA");
        await SeedAsync(TenantB, "BBB");

        using (CurrentTenant.Change(TenantA))
        {
            var rates = await GetRequiredService<IAdminExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput { MaxResultCount = 100 });
            rates.Items.Select(r => r.FromCurrency).ShouldBe(["AAA"]);
            rates.TotalCount.ShouldBe(1);

            var portal = await GetRequiredService<IExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput { MaxResultCount = 100 });
            portal.Items.Select(r => r.FromCurrency).ShouldBe(["AAA"]);

            var providers = await GetRequiredService<IProviderConfigurationAppService>().GetListAsync(new GetProviderConfigurationsInput { MaxResultCount = 100 });
            providers.Items.Select(p => p.ProviderKey).ShouldBe(["aaa-provider"]);
        }

        using (CurrentTenant.Change(null))
        {
            var hostRates = await GetRequiredService<IAdminExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput { MaxResultCount = 100 });
            hostRates.Items.Select(r => r.FromCurrency).ShouldBe(["HST"]);
        }
    }

    [Fact]
    public async Task A_view_only_user_can_list_but_every_write_is_refused()
    {
        Permissions.Grant(SufiFinanceExchangeRatesPermissions.Default);
        var rates = GetRequiredService<IAdminExchangeRateAppService>();
        var providers = GetRequiredService<IProviderConfigurationAppService>();

        using (CurrentTenant.Change(TenantA))
        {
            (await rates.GetListAsync(new GetExchangeRatesInput { MaxResultCount = 10 })).TotalCount.ShouldBe(0);
            (await providers.GetListAsync(new GetProviderConfigurationsInput { MaxResultCount = 10 })).TotalCount.ShouldBe(0);

            await Should.ThrowAsync<AbpAuthorizationException>(() => rates.CreateManualAsync(ManualRate("USD")));
            await Should.ThrowAsync<AbpAuthorizationException>(() => rates.UpdateManualAsync(Guid.NewGuid(), new UpdateManualExchangeRateDto { Rate = 1m, ExpiresAt = DateTime.UtcNow.AddDays(1) }));
            await Should.ThrowAsync<AbpAuthorizationException>(() => rates.DeleteManualAsync(Guid.NewGuid()));
            await Should.ThrowAsync<AbpAuthorizationException>(() => rates.RefreshAsync());
            await Should.ThrowAsync<AbpAuthorizationException>(() => providers.CreateAsync(Provider("view-only")));
            await Should.ThrowAsync<AbpAuthorizationException>(() => providers.UpdateAsync(Guid.NewGuid(), new UpdateProviderConfigurationDto { DisplayName = "view-only" }));
            await Should.ThrowAsync<AbpAuthorizationException>(() => providers.TestAsync(Guid.NewGuid()));
            await Should.ThrowAsync<AbpAuthorizationException>(() => providers.RefreshAsync(Guid.NewGuid()));

            (await rates.GetListAsync(new GetExchangeRatesInput { MaxResultCount = 10 })).TotalCount.ShouldBe(0);
        }
    }

    [Fact]
    public async Task A_stale_pair_is_expired_and_a_missing_pair_is_not_found()
    {
        Permissions.Grant(SufiFinanceExchangeRatesPermissions.Default, SufiFinanceExchangeRatesPermissions.ManageRates);
        var admin = GetRequiredService<IAdminExchangeRateAppService>();
        var quotes = GetRequiredService<IExchangeRateAppService>();
        var expired = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        await admin.CreateManualAsync(new CreateManualExchangeRateDto
        {
            FromCurrency = "USD", ToCurrency = "IRR", Rate = 600_000m, ExpiresAt = expired
        });
        await admin.CreateManualAsync(new CreateManualExchangeRateDto
        {
            FromCurrency = "USD", ToCurrency = "IRT", Rate = 60_000m, ExpiresAt = expired
        });
        await admin.CreateManualAsync(new CreateManualExchangeRateDto
        {
            FromCurrency = "EUR", ToCurrency = "USD", Rate = 1.1m, ExpiresAt = DateTime.UtcNow.AddDays(2)
        });

        var irr = await Should.ThrowAsync<BusinessException>(() => quotes.CreateQuoteAsync(Quote("USD", "IRR")));
        irr.Code.ShouldBe(SufiFinanceExchangeRatesErrorCodes.RateStale);
        irr.Data["FromCurrency"].ShouldBe("USD");
        irr.Data["ToCurrency"].ShouldBe("IRR");

        var irt = await Should.ThrowAsync<BusinessException>(() => quotes.CreateQuoteAsync(Quote("USD", "IRT")));
        irt.Code.ShouldBe(SufiFinanceExchangeRatesErrorCodes.RateStale);
        irt.Data["FromCurrency"].ShouldBe("USD");
        irt.Data["ToCurrency"].ShouldBe("IRT");

        var missing = await Should.ThrowAsync<BusinessException>(() => quotes.CreateQuoteAsync(Quote("GBP", "JPY")));
        missing.Code.ShouldBe(SufiFinanceExchangeRatesErrorCodes.RateNotFound);
        missing.Data["FromCurrency"].ShouldBe("GBP");
        missing.Data["ToCurrency"].ShouldBe("JPY");

        var fresh = await quotes.CreateQuoteAsync(Quote("EUR", "USD"));
        fresh.Rate.ShouldBe(1.1m);
        fresh.FromCurrency.ShouldBe("EUR");
        fresh.ToCurrency.ShouldBe("USD");
    }

    [Fact]
    public async Task Without_the_view_permission_even_listing_is_refused()
    {
        using (CurrentTenant.Change(TenantA))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput()));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IAdminExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput()));
        }
    }

    private async Task SeedAsync(Guid? tenantId, string currency)
    {
        using (CurrentTenant.Change(tenantId))
        {
            var rate = await GetRequiredService<IAdminExchangeRateAppService>().CreateManualAsync(ManualRate(currency));
            rate.FromCurrency.ShouldBe(currency);
            await GetRequiredService<IProviderConfigurationAppService>().CreateAsync(Provider(currency.ToLowerInvariant() + "-provider"));
        }
    }

    private static CreateConversionQuoteDto Quote(string from, string to) => new()
    {
        FromCurrency = from, ToCurrency = to, Amount = 1, Precision = 2
    };

    private static CreateManualExchangeRateDto ManualRate(string from) => new()
    {
        FromCurrency = from, ToCurrency = "IRR", Rate = 42m, ExpiresAt = DateTime.UtcNow.AddDays(1)
    };

    private static CreateProviderConfigurationDto Provider(string key) => new()
    {
        ProviderKey = key, DisplayName = key, ApiBaseUrl = "https://example.com", IsActive = false,
        RefreshMinutes = 60, MaxRateAgeMinutes = 120
    };
}

/// <summary>Grants exactly the permissions a test asks for, like a role in the permission store.</summary>
public sealed class TestPermissionChecker : IPermissionChecker
{
    private readonly HashSet<string> _granted = new(StringComparer.Ordinal);

    public void Grant(params string[] names) => _granted.UnionWith(names);

    public void Revoke(params string[] names)
    {
        foreach (var name in names)
        {
            _granted.Remove(name);
        }
    }

    public Task<bool> IsGrantedAsync(string name) => Task.FromResult(_granted.Contains(name));

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name) => IsGrantedAsync(name);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names) => IsGrantedAsync(null, names);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = _granted.Contains(name) ? PermissionGrantResult.Granted : PermissionGrantResult.Prohibited;
        }

        return Task.FromResult(result);
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiFinanceExchangeRatesApplicationContractsModule),
    typeof(SufiFinanceExchangeRatesEntityFrameworkCoreModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
// The full application module also pulls in licensing and background workers. Load just its assembly as part of
// this module, so its services are registered conventionally with ABP's interceptors and property injection.
[AdditionalAssembly(typeof(AdminExchangeRateAppService))]
public class ExchangeRatesSqliteTestModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<TestPermissionChecker>();
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(sp => sp.GetRequiredService<TestPermissionChecker>()));

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[SufiFinanceExchangeRatesDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connection)));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        context.ServiceProvider.GetRequiredService<SufiFinanceExchangeRatesDbContext>()
            .GetService<IRelationalDatabaseCreator>()
            .CreateTables();
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context) => _connection.Dispose();
}
