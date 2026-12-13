using NSubstitute;
using Shouldly;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Domain.Tests;

public class AiCreditLedgerManagerTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid LedgerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid EntryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid LotId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly DateTime Now = new(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PeriodStart = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PeriodEnd = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Grant_inserts_the_entry_and_updates_the_ledger_in_one_operation()
    {
        var ledger = new AiCreditLedger(LedgerId, TenantA);
        var ledgers = Substitute.For<IAiCreditLedgerRepository>();
        var entries = Substitute.For<IAiCreditLedgerEntryRepository>();
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(EntryId, LotId);
        ledgers.GetAsync(LedgerId).Returns(ledger);
        entries.FindBySourceKeyAsync(LedgerId, "grant-oct").Returns((AiCreditLedgerEntry?)null);
        ledgers.UpdateAsync(ledger).Returns(ledger);
        entries.InsertAsync(Arg.Any<AiCreditLedgerEntry>()).Returns(call => call.Arg<AiCreditLedgerEntry>());
        var manager = new AiCreditLedgerManager(ledgers, entries, guids);

        var entry = await manager.GrantIncludedAsync(LedgerId, 10m, "grant-oct", Now, planId: null, PeriodStart, PeriodEnd);

        entry.Id.ShouldBe(EntryId);
        ledger.IncludedLots.Single().Id.ShouldBe(LotId);
        ledger.IncludedBalance.ShouldBe(10m);
        await ledgers.Received(1).UpdateAsync(ledger);
        await entries.Received(1).InsertAsync(entry);
    }

    [Fact]
    public async Task Repeated_grant_does_not_insert_or_update_again()
    {
        var ledger = new AiCreditLedger(LedgerId, TenantA);
        var ledgers = Substitute.For<IAiCreditLedgerRepository>();
        var entries = Substitute.For<IAiCreditLedgerEntryRepository>();
        var guids = new QueueGuidGenerator(
            EntryId,
            LotId,
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            Guid.Parse("55555555-5555-5555-5555-555555555555"));
        ledgers.GetAsync(LedgerId).Returns(ledger);
        entries.FindBySourceKeyAsync(LedgerId, "grant-oct").Returns((AiCreditLedgerEntry?)null);
        ledgers.UpdateAsync(ledger).Returns(ledger);
        entries.InsertAsync(Arg.Any<AiCreditLedgerEntry>()).Returns(call => call.Arg<AiCreditLedgerEntry>());
        var manager = new AiCreditLedgerManager(ledgers, entries, guids);

        var first = await manager.GrantIncludedAsync(LedgerId, 10m, "grant-oct", Now, planId: null, PeriodStart, PeriodEnd);
        entries.ClearReceivedCalls();
        ledgers.ClearReceivedCalls();
        entries.FindBySourceKeyAsync(LedgerId, "grant-oct").Returns(first);

        var second = await manager.GrantIncludedAsync(LedgerId, 10m, "grant-oct", Now, planId: null, PeriodStart, PeriodEnd);

        second.Id.ShouldBe(first.Id);
        ledger.IncludedBalance.ShouldBe(10m);
        await ledgers.DidNotReceive().UpdateAsync(Arg.Any<AiCreditLedger>());
        await entries.DidNotReceive().InsertAsync(Arg.Any<AiCreditLedgerEntry>());
    }

    private sealed class QueueGuidGenerator : IGuidGenerator
    {
        private readonly Queue<Guid> _ids;

        public QueueGuidGenerator(params Guid[] ids)
        {
            _ids = new Queue<Guid>(ids);
        }

        public Guid Create() => _ids.Dequeue();
    }
}
