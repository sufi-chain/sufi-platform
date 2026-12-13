using System.Reflection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Features;
using Volo.Abp;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Domain.Tests;

public class AiCreditLedgerAccountTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly DateTime Now = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Ai_credit_feature_is_off_by_default()
    {
        var context = new RecordingFeatureDefinitionContext();
        new SufiFinanceFeatureDefinitionProvider().Define(context);

        var feature = context.GetGroupOrNull(SufiFinanceFeatures.GroupName)!
            .GetFeaturesWithChildren()
            .Single(item => item.Name == SufiFinanceFeatures.AiCredits);

        feature.DefaultValue.ShouldBe("false");
        context.GetGroupOrNull(SufiFinanceFeatures.GroupName)!
            .GetFeaturesWithChildren()
            .Count(item => item.Name == SufiFinanceFeatures.AiCredits)
            .ShouldBe(1);
    }

    [Fact]
    public void Ledger_errors_are_localized()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = File.ReadAllText(FindRepoFile(
                "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Domain.Shared/Localization/SufiFinance/"
                + culture + ".json"));
            json.ShouldContain("Feature:SufiFinance.AiCredits");
            json.ShouldContain("SufiFinance.Wallets:AiCreditLedgerNotReadable");
            json.ShouldContain("SufiFinance.Wallets:AiCreditTenantRequired");
        }
    }

    [Fact]
    public async Task Grant_is_idempotent_for_the_same_source_key()
    {
        var (account, ledgers, entries) = Create();

        var first = await account.GrantIncludedAsync(TenantA, 10.005m, "grant-oct");
        var second = await account.GrantIncludedAsync(TenantA, 10.005m, "grant-oct");

        first.Id.ShouldBe(second.Id);
        first.IncludedAmount.ShouldBe(10.01m);
        await ledgers.Received(1).InsertAsync(
            Arg.Any<AiCreditLedger>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        await entries.Received(1).InsertAsync(
            Arg.Any<AiCreditLedgerEntry>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Debit_uses_the_grace_setting_and_spends_included_credits_first()
    {
        var (account, _, _) = Create(graceLimit: 0m);
        await account.GrantIncludedAsync(TenantA, 3m, "grant");
        await account.TopUpPurchasedAsync(TenantA, 2m, "top-up");

        var debit = await account.DebitUsageAsync(TenantA, 4m, "usage-1");

        debit.IncludedAmount.ShouldBe(3m);
        debit.PurchasedAmount.ShouldBe(1m);
        var balance = await account.GetBalanceAsync(TenantA, TenantA);
        balance.Included.ShouldBe(0m);
        balance.Purchased.ShouldBe(1m);

        var denied = await Should.ThrowAsync<BusinessException>(() =>
            account.DebitUsageAsync(TenantA, 1.01m, "usage-past"));
        denied.Code.ShouldBe(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        (await account.GetBalanceAsync(TenantA, null)).Purchased.ShouldBe(1m);
    }

    [Fact]
    public async Task A_tenant_reads_only_its_own_balance()
    {
        var (account, _, _) = Create();
        await account.TopUpPurchasedAsync(TenantA, 5m, "top-up");

        var own = await account.GetBalanceAsync(TenantA, TenantA);
        var host = await account.GetBalanceAsync(TenantA, null);
        own.Purchased.ShouldBe(5m);
        host.Total.ShouldBe(5m);

        var missing = await account.GetBalanceAsync(TenantB, TenantB);
        missing.Total.ShouldBe(0m);

        var denied = await Should.ThrowAsync<BusinessException>(() =>
            account.GetBalanceAsync(TenantA, TenantB));
        denied.Code.ShouldBe(SufiFinanceWalletsErrorCodes.AiCreditLedgerNotReadable);

        var empty = await Should.ThrowAsync<BusinessException>(() =>
            account.GetBalanceAsync(Guid.Empty, null));
        empty.Code.ShouldBe(SufiFinanceWalletsErrorCodes.AiCreditTenantRequired);
    }

    private static (AiCreditLedgerAccount Account, IAiCreditLedgerRepository Ledgers, IAiCreditLedgerEntryRepository Entries) Create(
        decimal graceLimit = 2m)
    {
        var ledgers = Substitute.For<IAiCreditLedgerRepository>();
        var entries = Substitute.For<IAiCreditLedgerEntryRepository>();
        AiCreditLedger? stored = null;
        AiCreditLedgerEntry? recorded = null;
        var recordedByKey = new Dictionary<string, AiCreditLedgerEntry>(StringComparer.Ordinal);

        ledgers.FindBySubjectTenantAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => stored != null && stored.SubjectTenantId == call.ArgAt<Guid>(0) ? stored : null);
        ledgers.InsertAsync(Arg.Any<AiCreditLedger>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => stored = call.Arg<AiCreditLedger>());
        ledgers.GetAsync(Arg.Any<Guid>())
            .Returns(_ => stored!);
        ledgers.UpdateAsync(Arg.Any<AiCreditLedger>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<AiCreditLedger>());

        entries.FindBySourceKeyAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => recordedByKey.TryGetValue(call.ArgAt<string>(1), out recorded) ? recorded : null);
        entries.InsertAsync(Arg.Any<AiCreditLedgerEntry>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var entry = call.Arg<AiCreditLedgerEntry>();
                recordedByKey[entry.SourceKey] = entry;
                return entry;
            });

        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        var grace = Substitute.For<AiCreditNegativeGraceReader>(Substitute.For<ISettingProvider>());
        grace.GetAsync().Returns(graceLimit);
        var manager = new AiCreditLedgerManager(ledgers, entries, guids);
        var account = new AiCreditLedgerAccount(
            ledgers,
            entries,
            manager,
            grace,
            guids,
            clock,
            new TestCurrentTenant());
        return (account, ledgers, entries);
    }

    private static string FindRepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }

    private sealed class TestCurrentTenant : ICurrentTenant
    {
        public bool IsAvailable => Id.HasValue;

        public Guid? Id { get; private set; }

        public string? Name { get; private set; }

        public IDisposable Change(Guid? id, string? name = null)
        {
            var previousId = Id;
            var previousName = Name;
            Id = id;
            Name = name;
            return new Reset(() =>
            {
                Id = previousId;
                Name = previousName;
            });
        }

        private sealed class Reset(Action action) : IDisposable
        {
            public void Dispose() => action();
        }
    }

    private sealed class RecordingFeatureDefinitionContext : IFeatureDefinitionContext
    {
        private readonly List<FeatureGroupDefinition> _groups = [];

        public FeatureGroupDefinition AddGroup(string name, ILocalizableString? displayName = null)
        {
            var group = (FeatureGroupDefinition)typeof(FeatureGroupDefinition)
                .GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    [typeof(string), typeof(ILocalizableString)])!
                .Invoke([name, displayName]);
            _groups.Add(group);
            return group;
        }

        public FeatureGroupDefinition? GetGroupOrNull(string name) =>
            _groups.FirstOrDefault(group => group.Name == name);

        public void RemoveGroup(string name) => _groups.RemoveAll(group => group.Name == name);
    }
}
