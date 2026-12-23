using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// FIN-08: a stored manual rate can be corrected or removed. Provider rows cannot.
/// A conversion quote keeps its own snapshot, so deleting the rate does not invalidate it.
/// </summary>
public class ManualExchangeRateEditTests : AbpIntegratedTest<ExchangeRatesSqliteTestModule>
{
    private static readonly Guid TenantA = Guid.Parse("c0000000-0000-0000-0000-000000000096");
    private static readonly Guid TenantB = Guid.Parse("d0000000-0000-0000-0000-000000000096");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public ManualExchangeRateEditTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(
            SufiFinanceExchangeRatesPermissions.Default,
            SufiFinanceExchangeRatesPermissions.ManageRates);
    }

    [Fact]
    public async Task DeleteManual_RemovesRate()
    {
        var admin = GetRequiredService<IAdminExchangeRateAppService>();
        var created = await admin.CreateManualAsync(Manual("EUR", "TRY", 30m));
        await admin.DeleteManualAsync(created.Id);
        (await admin.GetListAsync(new GetExchangeRatesInput { MaxResultCount = 20 })).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task DeleteManual_ProviderRate_Refused()
    {
        var id = await InsertProviderRateAsync();
        var error = await Should.ThrowAsync<BusinessException>(() =>
            GetRequiredService<IAdminExchangeRateAppService>().DeleteManualAsync(id));
        error.Code.ShouldBe(SufiFinanceExchangeRatesErrorCodes.ManualRateOnly);
        (await GetRequiredService<IAdminExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput { MaxResultCount = 20 }))
            .Items.ShouldContain(rate => rate.Id == id);
    }

    [Fact]
    public async Task DeleteManual_OtherTenant_NotFound()
    {
        Guid id;
        using (GetRequiredService<ICurrentTenant>().Change(TenantA))
        {
            id = (await GetRequiredService<IAdminExchangeRateAppService>().CreateManualAsync(Manual("EUR", "TRY", 30m))).Id;
        }

        using (GetRequiredService<ICurrentTenant>().Change(TenantB))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                GetRequiredService<IAdminExchangeRateAppService>().DeleteManualAsync(id));
        }
    }

    [Fact]
    public async Task DeleteManual_NoPermission_Forbidden()
    {
        var created = await GetRequiredService<IAdminExchangeRateAppService>().CreateManualAsync(Manual("EUR", "TRY", 30m));
        GetRequiredService<TestPermissionChecker>().Revoke(SufiFinanceExchangeRatesPermissions.ManageRates);
        await Should.ThrowAsync<AbpAuthorizationException>(() =>
            GetRequiredService<IAdminExchangeRateAppService>().DeleteManualAsync(created.Id));
    }

    [Fact]
    public async Task CreateManual_7_77_Stored_7_77()
    {
        var created = await GetRequiredService<IAdminExchangeRateAppService>().CreateManualAsync(Manual("EUR", "TRY", 7.77m));
        created.Rate.ShouldBe(7.77m);
        (await GetRequiredService<IAdminExchangeRateAppService>().GetListAsync(new GetExchangeRatesInput { MaxResultCount = 20 }))
            .Items.Single().Rate.ShouldBe(7.77m);
    }

    [Fact]
    public async Task Freshness_filter_pages_after_expired_rates_are_excluded()
    {
        var admin = GetRequiredService<IAdminExchangeRateAppService>();
        var portal = GetRequiredService<IExchangeRateAppService>();
        await admin.CreateManualAsync(Manual("EUR", "TRY", 30m));
        await InsertExpiredRateAsync();

        var fresh = await portal.GetListAsync(new GetExchangeRatesInput { IsFresh = true, MaxResultCount = 1 });
        fresh.TotalCount.ShouldBe(1);
        fresh.Items.Count.ShouldBe(1);
        fresh.Items.Single().FromCurrency.ShouldBe("EUR");
        fresh.Items.Single().IsFresh.ShouldBeTrue();

        var stale = await admin.GetListAsync(new GetExchangeRatesInput { IsFresh = false, MaxResultCount = 10 });
        stale.TotalCount.ShouldBe(1);
        stale.Items.Single().FromCurrency.ShouldBe("USD");
        stale.Items.Single().IsFresh.ShouldBeFalse();
    }

    [Fact]
    public async Task UpdateManual_ChangesRate()
    {
        var admin = GetRequiredService<IAdminExchangeRateAppService>();
        var created = await admin.CreateManualAsync(Manual("EUR", "TRY", 30m));
        var expires = DateTime.UtcNow.AddDays(9);
        var updated = await admin.UpdateManualAsync(created.Id, new UpdateManualExchangeRateDto
        {
            Rate = 31.5m,
            ExpiresAt = expires,
            Notes = "corrected"
        });
        updated.Rate.ShouldBe(31.5m);
        updated.Notes.ShouldBe("corrected");
        updated.FromCurrency.ShouldBe("EUR");
        updated.ToCurrency.ShouldBe("TRY");
        updated.IsManual.ShouldBeTrue();
    }

    private async Task<Guid> InsertProviderRateAsync()
    {
        var guids = GetRequiredService<IGuidGenerator>();
        var now = GetRequiredService<IClock>().Now;
        var rate = new ExchangeRate(guids.Create(), null, "EUR", "TRY", 30m, "ecb", false, 0, now, now.AddDays(2), guids.Create());
        await GetRequiredService<IExchangeRateRepository>().InsertAsync(rate, autoSave: true);
        return rate.Id;
    }

    private async Task InsertExpiredRateAsync()
    {
        var guids = GetRequiredService<IGuidGenerator>();
        var now = GetRequiredService<IClock>().Now;
        var rate = new ExchangeRate(
            guids.Create(), null, "USD", "IRR", 42m, "manual", true, 0, now.AddDays(-3), now.AddDays(-1), guids.Create());
        await GetRequiredService<IExchangeRateRepository>().InsertAsync(rate, autoSave: true);
    }

    private static CreateManualExchangeRateDto Manual(string from, string to, decimal rate) => new()
    {
        FromCurrency = from,
        ToCurrency = to,
        Rate = rate,
        ExpiresAt = DateTime.UtcNow.AddDays(2)
    };
}
