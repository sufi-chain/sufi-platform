using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class ZarinPalRecoveryLogicTests
{
    [Fact]
    public void Reconciliation_is_due_only_at_or_after_the_Tehran_hour_for_the_previous_day()
    {
        var zone = ZarinPalRecoverySchedule.Tehran();
        var before = TimeZoneInfo.ConvertTimeToUtc(
            new DateTime(2026, 11, 3, 2, 30, 0, DateTimeKind.Unspecified),
            zone);
        var previous = ZarinPalRecoverySchedule.PreviousTehranDay(before);
        previous.ShouldBe("2026-11-02");
        ZarinPalRecoverySchedule.IsReconciliationDue(before, 3, previous).ShouldBeFalse();

        var after = TimeZoneInfo.ConvertTimeToUtc(
            new DateTime(2026, 11, 3, 3, 5, 0, DateTimeKind.Unspecified),
            zone);
        ZarinPalRecoverySchedule.PreviousTehranDay(after).ShouldBe("2026-11-02");
        ZarinPalRecoverySchedule.IsReconciliationDue(after, 3, "2026-11-02").ShouldBeTrue();
        ZarinPalRecoverySchedule.IsReconciliationDue(after, 3, "2026-11-03").ShouldBeFalse();
    }

    [Fact]
    public void Tehran_day_treats_an_unspecified_clock_as_utc()
    {
        var clockNow = new DateTime(2026, 11, 2, 23, 40, 0, DateTimeKind.Unspecified);
        var utc = new DateTime(2026, 11, 2, 23, 40, 0, DateTimeKind.Utc);

        ZarinPalRecoverySchedule.AsUtc(clockNow).Kind.ShouldBe(DateTimeKind.Utc);
        ZarinPalRecoverySchedule.AsUtc(clockNow).ShouldBe(utc);
        ZarinPalRecoverySchedule.TehranDay(clockNow).ShouldBe(ZarinPalRecoverySchedule.TehranDay(utc));
        ZarinPalRecoverySchedule.TehranDay(clockNow).ShouldBe("2026-11-03");
        ZarinPalRecoverySchedule.PreviousTehranDay(clockNow).ShouldBe("2026-11-02");
        ZarinPalRecoverySchedule.IsReconciliationDue(clockNow, 3, "2026-11-02").ShouldBeTrue();
        ZarinPalRecoverySchedule.IsReconciliationDue(clockNow, 3, "2026-11-01").ShouldBeFalse();

        var beforeTehranMidnight = new DateTime(2026, 11, 2, 20, 29, 0, DateTimeKind.Unspecified);
        ZarinPalRecoverySchedule.TehranDay(beforeTehranMidnight).ShouldBe("2026-11-02");
    }

    [Fact]
    public void Reversed_rows_match_a_refund_and_mismatch_a_completed_payment()
    {
        var refunded = Ledger(PaymentStatus.Refunded, 1_000m, "A-refund", "ref-refund");
        var completed = Ledger(PaymentStatus.Completed, 2_000m, "A-done", "ref-done");
        var rows = new[]
        {
            Row("A-refund", "ref-refund", 1_000, ZarinPalReportRowKind.Reversed),
            Row("A-done", "ref-done", 2_000, ZarinPalReportRowKind.Reversed)
        };

        var drafts = ZarinPalReconciliationMatcher.Match(rows, [refunded, completed], (amount, _) => (long)amount);

        drafts.Single(item => item.PaymentRequestId == refunded.Id).Bucket.ShouldBe(ZarinPalReconciliationBucket.Matched);
        var mismatch = drafts.Single(item => item.PaymentRequestId == completed.Id);
        mismatch.Bucket.ShouldBe(ZarinPalReconciliationBucket.AmountMismatch);
        mismatch.Note.ShouldBe("ReversedAtGateway");
    }

    private static ZarinPalLedgerPayment Ledger(PaymentStatus status, decimal amount, string authority, string reference)
        => new(Guid.NewGuid(), authority, reference, amount, "IRR", status, new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc));

    private static ZarinPalReportTransaction Row(string authority, string reference, long rials, ZarinPalReportRowKind kind)
        => new(authority, reference, rials, kind, null);
}
