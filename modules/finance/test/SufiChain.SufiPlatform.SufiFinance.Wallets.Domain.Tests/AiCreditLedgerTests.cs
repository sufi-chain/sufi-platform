using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Domain.Tests;

public class AiCreditLedgerTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid PlanId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly DateTime Now = new(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PeriodStart = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PeriodEnd = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime NextPeriodStart = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime NextPeriodEnd = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Credit_unit_is_usd_pegged_two_decimals_and_not_cash()
    {
        AiCreditUnit.CurrencyCode.ShouldBe(SufiFinanceCurrencyCodes.Aic);
        AiCreditUnit.CurrencyCode.ShouldBe("AIC");
        AiCreditUnit.PegCurrencyCode.ShouldBe(SufiFinanceCurrencyCodes.Usd);
        AiCreditUnit.UnitsPerPegCurrency.ShouldBe(1m);
        AiCreditUnit.DecimalPlaces.ShouldBe(2);
        AiCreditUnit.IsCash.ShouldBeFalse();
        AiCreditUnit.IsRefundable.ShouldBeFalse();
        AiCreditUnit.Round(1.005m).ShouldBe(1.01m);
        AiCreditUnit.Round(1.004m).ShouldBe(1.00m);
    }

    [Fact]
    public void Ledger_is_host_scoped_for_one_tenant()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);

        ledger.TenantId.ShouldBeNull();
        ledger.SubjectTenantId.ShouldBe(TenantA);

        var exception = Should.Throw<BusinessException>(() => new AiCreditLedger(Guid.NewGuid(), Guid.Empty));
        exception.Code.ShouldBe(SufiFinanceWalletsErrorCodes.AiCreditTenantRequired);
    }

    [Fact]
    public void Grant_is_idempotent_and_records_the_plan_period()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);

        var first = Grant(ledger, 10.005m, "grant-oct", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        var second = Grant(ledger, 10.005m, "grant-oct", first, PlanId, PeriodStart, PeriodEnd);

        first.Id.ShouldBe(second.Id);
        ledger.IncludedBalance.ShouldBe(10.01m);
        ledger.PurchasedBalance.ShouldBe(0m);
        ledger.PlanId.ShouldBe(PlanId);
        ledger.IncludedPeriodStart.ShouldBe(PeriodStart);
        ledger.IncludedPeriodEnd.ShouldBe(PeriodEnd);
        ledger.IncludedLots.Count.ShouldBe(1);
        ledger.IncludedLots.Single().Remaining.ShouldBe(10.01m);
        first.Movement.ShouldBe(AiCreditLedgerMovement.Grant);
        first.IncludedAmount.ShouldBe(10.01m);
        first.PlanId.ShouldBe(PlanId);
    }

    [Fact]
    public void Grant_with_the_same_source_key_and_a_different_amount_conflicts()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        var first = Grant(ledger, 5m, "grant-oct", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);

        var exception = Should.Throw<BusinessException>(() =>
            Grant(ledger, 6m, "grant-oct", first, PlanId, PeriodStart, PeriodEnd));

        exception.Code.ShouldBe(SufiFinanceWalletsErrorCodes.IdempotencyConflict);
        ledger.IncludedBalance.ShouldBe(5m);
        ledger.IncludedLots.Single().Remaining.ShouldBe(5m);
    }

    [Fact]
    public void Debit_consumes_included_credits_before_purchased_credits()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 3m, "grant", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        TopUp(ledger, 2m, "top-up");

        var debit = Debit(ledger, 4m, "usage-1", graceLimit: 0m);

        debit.IncludedAmount.ShouldBe(3m);
        debit.PurchasedAmount.ShouldBe(1m);
        debit.IncludedBalanceAfter.ShouldBe(0m);
        debit.PurchasedBalanceAfter.ShouldBe(1m);
        ledger.IncludedBalance.ShouldBe(0m);
        ledger.PurchasedBalance.ShouldBe(1m);
        ledger.IncludedLots.ShouldBeEmpty();
        ledger.PlanId.ShouldBe(PlanId);
    }

    [Fact]
    public void Debit_is_idempotent_for_the_same_source_key()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 5m, "grant");

        var first = Debit(ledger, 1.5m, "usage-1", graceLimit: 0m);
        var second = Debit(ledger, 1.5m, "usage-1", graceLimit: 0m, recordedEntry: first);

        first.Id.ShouldBe(second.Id);
        ledger.IncludedBalance.ShouldBe(3.5m);
        ledger.IncludedLots.Single().Remaining.ShouldBe(3.5m);
    }

    [Fact]
    public void Debit_does_not_change_balances_when_credits_are_insufficient()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 1m, "grant");
        TopUp(ledger, 1m, "top-up");

        var exception = Should.Throw<BusinessException>(() =>
            Debit(ledger, 2.01m, "usage-1", graceLimit: 0m));

        exception.Code.ShouldBe(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        ledger.IncludedBalance.ShouldBe(1m);
        ledger.PurchasedBalance.ShouldBe(1m);
    }

    [Fact]
    public void Expiry_zeroes_included_credits_and_leaves_purchased_credits()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 4m, "grant", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        TopUp(ledger, 6m, "top-up");
        Debit(ledger, 1m, "usage", graceLimit: 0m);

        var first = Expire(ledger, "expire-oct", PeriodStart, PeriodEnd);
        var second = Expire(ledger, "expire-oct", PeriodStart, PeriodEnd, first);

        first.Id.ShouldBe(second.Id);
        first.Movement.ShouldBe(AiCreditLedgerMovement.Expiry);
        first.IncludedAmount.ShouldBe(3m);
        first.PurchasedAmount.ShouldBe(0m);
        first.PeriodStart.ShouldBe(PeriodStart);
        first.PeriodEnd.ShouldBe(PeriodEnd);
        ledger.IncludedBalance.ShouldBe(0m);
        ledger.PurchasedBalance.ShouldBe(6m);
        ledger.IncludedLots.ShouldBeEmpty();
    }

    [Fact]
    public void Late_expiry_after_a_new_grant_removes_only_the_closed_period()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 10m, "grant-oct", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        Grant(ledger, 20m, "grant-nov", planId: PlanId, periodStart: NextPeriodStart, periodEnd: NextPeriodEnd);

        var expiry = Expire(ledger, "expire-oct", PeriodStart, PeriodEnd);
        var replay = Expire(ledger, "expire-oct", PeriodStart, PeriodEnd, expiry);

        expiry.Id.ShouldBe(replay.Id);
        expiry.IncludedAmount.ShouldBe(10m);
        expiry.PeriodStart.ShouldBe(PeriodStart);
        expiry.PeriodEnd.ShouldBe(PeriodEnd);
        ledger.IncludedBalance.ShouldBe(20m);
        ledger.PurchasedBalance.ShouldBe(0m);
        ledger.IncludedPeriodStart.ShouldBe(NextPeriodStart);
        ledger.IncludedPeriodEnd.ShouldBe(NextPeriodEnd);
        var remaining = ledger.IncludedLots.Single();
        remaining.PeriodStart.ShouldBe(NextPeriodStart);
        remaining.PeriodEnd.ShouldBe(NextPeriodEnd);
        remaining.Remaining.ShouldBe(20m);
    }

    [Fact]
    public void Usage_draws_the_earlier_included_period_before_the_later_grant()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 10m, "grant-oct", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        Grant(ledger, 20m, "grant-nov", planId: PlanId, periodStart: NextPeriodStart, periodEnd: NextPeriodEnd);

        var debit = Debit(ledger, 4m, "usage", graceLimit: 0m);
        var expiry = Expire(ledger, "expire-oct", PeriodStart, PeriodEnd);

        debit.IncludedAmount.ShouldBe(4m);
        debit.PurchasedAmount.ShouldBe(0m);
        expiry.IncludedAmount.ShouldBe(6m);
        ledger.IncludedBalance.ShouldBe(20m);
        ledger.IncludedLots.Single().PeriodStart.ShouldBe(NextPeriodStart);
        ledger.IncludedLots.Single().Remaining.ShouldBe(20m);
    }

    [Fact]
    public void Tenant_reads_only_its_own_balance()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 8m, "grant");
        TopUp(ledger, 2m, "top-up");

        var own = ledger.ReadBalance(TenantA);
        var host = ledger.ReadBalance(null);

        own.Included.ShouldBe(8m);
        own.Purchased.ShouldBe(2m);
        own.Total.ShouldBe(10m);
        host.Total.ShouldBe(10m);

        var exception = Should.Throw<BusinessException>(() => ledger.ReadBalance(TenantB));
        exception.Code.ShouldBe(SufiFinanceWalletsErrorCodes.AiCreditLedgerNotReadable);
    }

    [Fact]
    public void Debit_into_grace_succeeds_and_a_debit_past_grace_throws()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 1m, "grant");
        TopUp(ledger, 1m, "top-up");

        var debit = Debit(ledger, 4m, "usage-grace", graceLimit: 2m);

        debit.IncludedAmount.ShouldBe(1m);
        debit.PurchasedAmount.ShouldBe(3m);
        ledger.IncludedBalance.ShouldBe(0m);
        ledger.PurchasedBalance.ShouldBe(-2m);

        var beforeIncluded = ledger.IncludedBalance;
        var beforePurchased = ledger.PurchasedBalance;
        var exception = Should.Throw<BusinessException>(() =>
            Debit(ledger, 0.01m, "usage-past", graceLimit: 2m));

        exception.Code.ShouldBe(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        ledger.IncludedBalance.ShouldBe(beforeIncluded);
        ledger.PurchasedBalance.ShouldBe(beforePurchased);
    }

    [Fact]
    public void Expiry_keeps_a_negative_purchased_balance()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Grant(ledger, 1m, "grant", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        Debit(ledger, 3m, "usage", graceLimit: 2m);

        ledger.IncludedBalance.ShouldBe(0m);
        ledger.PurchasedBalance.ShouldBe(-2m);

        Grant(ledger, 4m, "grant-next", planId: PlanId, periodStart: PeriodStart, periodEnd: PeriodEnd);
        Expire(ledger, "expire", PeriodStart, PeriodEnd);

        ledger.IncludedBalance.ShouldBe(0m);
        ledger.PurchasedBalance.ShouldBe(-2m);
        ledger.IncludedLots.ShouldBeEmpty();
    }

    [Fact]
    public void Top_up_pays_a_purchased_deficit_before_the_balance_turns_positive()
    {
        var ledger = new AiCreditLedger(Guid.NewGuid(), TenantA);
        Debit(ledger, 2m, "usage", graceLimit: 2m);
        ledger.PurchasedBalance.ShouldBe(-2m);

        var topUp = TopUp(ledger, 3m, "top-up");

        topUp.PurchasedAmount.ShouldBe(3m);
        topUp.PurchasedBalanceAfter.ShouldBe(1m);
        ledger.IncludedBalance.ShouldBe(0m);
        ledger.PurchasedBalance.ShouldBe(1m);
    }

    [Fact]
    public void Negative_grace_setting_default_is_defined_once()
    {
        var context = new RecordingSettingDefinitionContext();
        new SufiFinanceSettingDefinitionProvider().Define(context);

        var definition = context.GetOrNull(SufiFinanceSettings.AiCreditNegativeGrace);
        definition.ShouldNotBeNull();
        definition!.Name.ShouldBe("SufiFinance.AiCredit.NegativeGrace");
        definition.DefaultValue.ShouldBe("2.00");
        definition.Providers.ShouldContain(DefaultValueSettingValueProvider.ProviderName);
        definition.Providers.ShouldContain(ConfigurationSettingValueProvider.ProviderName);
        definition.Providers.ShouldContain(GlobalSettingValueProvider.ProviderName);
        definition.Providers.ShouldNotContain(TenantSettingValueProvider.ProviderName);
        definition.Providers.ShouldNotContain(UserSettingValueProvider.ProviderName);
        context.GetAll().Count(item => item.Name == SufiFinanceSettings.AiCreditNegativeGrace).ShouldBe(1);
        context.GetOrNull(SufiFinanceSettings.VatPercent)!.Providers.ShouldBeEmpty();

        var usdRate = context.GetOrNull(SufiFinanceSettings.UsdToIrrRate);
        usdRate.ShouldNotBeNull();
        usdRate!.DefaultValue.ShouldBe(string.Empty);
        usdRate.IsVisibleToClients.ShouldBeFalse();
        usdRate.Providers.ShouldNotContain(TenantSettingValueProvider.ProviderName);
        context.GetOrNull(SufiFinanceSettings.UsdToIrrRateUpdatedAt).ShouldNotBeNull();
    }

    private static AiCreditLedgerEntry Grant(
        AiCreditLedger ledger,
        decimal amount,
        string sourceKey,
        AiCreditLedgerEntry? recordedEntry = null,
        Guid? planId = null,
        DateTime? periodStart = null,
        DateTime? periodEnd = null)
    {
        return ledger.GrantIncluded(
            Guid.NewGuid(),
            SimpleGuidGenerator.Instance.Create(),
            amount,
            sourceKey,
            Now,
            recordedEntry,
            planId,
            periodStart,
            periodEnd);
    }

    private static AiCreditLedgerEntry TopUp(
        AiCreditLedger ledger,
        decimal amount,
        string sourceKey,
        AiCreditLedgerEntry? recordedEntry = null)
    {
        return ledger.TopUpPurchased(Guid.NewGuid(), amount, sourceKey, Now, recordedEntry);
    }

    private static AiCreditLedgerEntry Debit(
        AiCreditLedger ledger,
        decimal amount,
        string sourceKey,
        decimal graceLimit,
        AiCreditLedgerEntry? recordedEntry = null)
    {
        return ledger.DebitUsage(Guid.NewGuid(), amount, sourceKey, Now, graceLimit, recordedEntry);
    }

    private static AiCreditLedgerEntry Expire(
        AiCreditLedger ledger,
        string sourceKey,
        DateTime? periodStart,
        DateTime? periodEnd,
        AiCreditLedgerEntry? recordedEntry = null)
    {
        return ledger.ExpireIncluded(
            Guid.NewGuid(),
            sourceKey,
            Now,
            periodStart,
            periodEnd,
            recordedEntry);
    }

    private sealed class RecordingSettingDefinitionContext : ISettingDefinitionContext
    {
        private readonly List<SettingDefinition> _definitions = [];

        public SettingDefinition? GetOrNull(string name) =>
            _definitions.FirstOrDefault(definition => definition.Name == name);

        public IReadOnlyList<SettingDefinition> GetAll() => _definitions;

        public void Add(params SettingDefinition[] definitions) => _definitions.AddRange(definitions);
    }
}
