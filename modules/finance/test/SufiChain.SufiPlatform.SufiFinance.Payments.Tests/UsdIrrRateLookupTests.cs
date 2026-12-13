using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// sufi-chain#408: the host USD→IRR setting is the manual rate used at payment.
/// An empty setting falls through to the exchange-rate table.
/// </summary>
public class UsdIrrRateLookupTests
{
    private static readonly DateTime Now = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task The_host_setting_quotes_irr_and_irt_without_reading_the_table()
    {
        var rates = Substitute.For<IExchangeRateRepository>();
        var lookup = CreateLookup(rates, Settings("600000"));

        (await lookup.FindManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBe(600_000m);
        (await lookup.FindManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irt, Now))
            .ShouldBe(60_000m);

        await rates.DidNotReceive().GetCandidatesAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task An_empty_host_setting_uses_the_manual_table_rate()
    {
        var rates = Substitute.For<IExchangeRateRepository>();
        rates.GetCandidatesAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<CancellationToken>())
            .Returns(new List<ExchangeRate>
            {
                new(
                    Guid.NewGuid(),
                    tenantId: null,
                    SufiFinanceCurrencyCodes.Usd,
                    SufiFinanceCurrencyCodes.Irr,
                    500_000m,
                    "manual",
                    isManual: true,
                    priority: int.MinValue,
                    observedAt: Now,
                    expiresAt: Now.AddDays(1),
                    eventId: Guid.NewGuid())
            });

        var lookup = CreateLookup(rates, Settings(null));

        (await lookup.FindManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBe(500_000m);
    }

    [Fact]
    public async Task A_reverse_irr_to_usd_pair_is_not_the_forward_rate()
    {
        var rates = Substitute.For<IExchangeRateRepository>();
        rates.GetCandidatesAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<ExchangeRate>
            {
                Manual(SufiFinanceCurrencyCodes.Irr, SufiFinanceCurrencyCodes.Usd, 10m, tenantId: null, Now)
            });

        var lookup = CreateLookup(rates, Settings(null));

        (await lookup.FindManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBeNull();
    }

    [Fact]
    public async Task A_host_manual_row_beats_a_newer_tenant_row()
    {
        var tenantId = Guid.Parse("56500000-0000-0000-0000-000000000565");
        var rates = Substitute.For<IExchangeRateRepository>();
        rates.GetCandidatesAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<ExchangeRate>
            {
                Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 500_000m, tenantId: null, Now.AddMinutes(-5)),
                Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 10m, tenantId, Now)
            });

        var lookup = CreateLookup(rates, Settings(null), tenantId);

        (await lookup.FindManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBe(500_000m);
    }

    [Fact]
    public async Task Host_pricing_ignores_a_tenant_rate_when_the_host_has_none()
    {
        var tenantId = Guid.Parse("56500000-0000-0000-0000-000000000565");
        var rates = Substitute.For<IExchangeRateRepository>();
        rates.GetCandidatesAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<ExchangeRate>
            {
                Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 1m, tenantId, Now)
            });

        var lookup = CreateLookup(rates, Settings(null), tenantId);

        (await lookup.FindHostManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBeNull();
    }

    [Fact]
    public async Task Host_pricing_never_lets_a_tenant_rate_override_the_host_rate()
    {
        var tenantId = Guid.Parse("56500000-0000-0000-0000-000000000565");
        var rates = Substitute.For<IExchangeRateRepository>();
        rates.GetCandidatesAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<ExchangeRate>
            {
                Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 500_000m, tenantId: null, Now.AddMinutes(-5)),
                Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 1m, tenantId, Now)
            });

        var lookup = CreateLookup(rates, Settings(null), tenantId);

        (await lookup.FindHostManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBe(500_000m);
    }

    [Fact]
    public async Task Host_pricing_reads_the_setting_and_the_row_with_the_tenant_cleared()
    {
        var tenantId = Guid.Parse("56500000-0000-0000-0000-000000000565");
        Guid? active = tenantId;
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(_ => active);
        tenant.Change(null, null).Returns(_ =>
        {
            var previous = active;
            active = null;
            var scope = Substitute.For<IDisposable>();
            scope.When(disposable => disposable.Dispose()).Do(_ => active = previous);
            return scope;
        });

        var reads = 0;
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.UsdToIrrRate).Returns(_ =>
        {
            active.ShouldBeNull();
            return ++reads == 1 ? "600000" : null;
        });
        var rates = Substitute.For<IExchangeRateRepository>();
        rates.GetCandidatesAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                active.ShouldBeNull();
                return new List<ExchangeRate>
                {
                    Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 1m, tenantId, Now),
                    Manual(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, 500_000m, tenantId: null, Now)
                };
            });
        var filter = Substitute.For<IDataFilter>();
        var lookup = new ExchangeRateLookup(rates, settings, filter, tenant);

        (await lookup.FindHostManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBe(600_000m);
        active.ShouldBe(tenantId);

        (await lookup.FindHostManualUsableRateAsync(SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Now))
            .ShouldBe(500_000m);
        active.ShouldBe(tenantId);
        await rates.Received(1).GetCandidatesAsync(
            SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void An_unset_rate_does_not_quote()
    {
        UsdIrrManualRate.ParseIrrPerUsd(null).ShouldBeNull();
        UsdIrrManualRate.ParseIrrPerUsd("0").ShouldBeNull();
        UsdIrrManualRate.ParseIrrPerUsd("-1").ShouldBeNull();
        UsdIrrManualRate.Quote(null, SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr).ShouldBeNull();
    }

    private static ISettingProvider Settings(string? rate)
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.UsdToIrrRate).Returns(rate);
        return settings;
    }

    private static ExchangeRateLookup CreateLookup(IExchangeRateRepository rates, ISettingProvider settings, Guid? tenantId = null)
    {
        var filter = Substitute.For<IDataFilter>();
        filter.Disable<IMultiTenant>().Returns(Substitute.For<IDisposable>());
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);
        tenant.Change(null, null).Returns(Substitute.For<IDisposable>());
        return new ExchangeRateLookup(rates, settings, filter, tenant);
    }

    private static ExchangeRate Manual(
        string from,
        string to,
        decimal rate,
        Guid? tenantId,
        DateTime observedAt) => new(
        Guid.NewGuid(),
        tenantId,
        from,
        to,
        rate,
        "manual",
        isManual: true,
        priority: int.MinValue,
        observedAt: observedAt,
        expiresAt: Now.AddDays(1),
        eventId: Guid.NewGuid());
}
