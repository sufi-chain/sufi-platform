using System.Globalization;
using Shouldly;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>
/// FIN-44: a picked due date is the end of that day in the tenant zone, stored as UTC.
/// </summary>
public class InvoiceDueDateTests
{
    private static readonly DateOnly Day = new(2026, 12, 1);
    private static readonly TimeZoneInfo Tehran = UserTimeZoneDisplay.Resolve("Asia/Tehran");

    [Fact]
    public void InvoiceEditor_DueDatePicked_1405_09_10_SavesEndOfThatDayInTenantZone_AsUtc()
    {
        var stored = UserTimeZoneDisplay.EndOfLocalDayAsUtc(Day, Tehran);

        stored.Kind.ShouldBe(DateTimeKind.Utc);
        stored.ShouldBe(new DateTime(2026, 12, 1, 20, 29, 59, 999, DateTimeKind.Utc));
        UserTimeZoneDisplay.LocalDate(stored, Tehran).ShouldBe(Day);
    }

    [Fact]
    public void Expire_DueDateEndOfDayTehran_NotExpiredAt0330TehranOnD()
    {
        var invoice = Issued(UserTimeZoneDisplay.EndOfLocalDayAsUtc(Day, Tehran));
        var at0330 = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        var error = Should.Throw<BusinessException>(() => invoice.Expire(at0330, Guid.NewGuid()));
        error.Code.ShouldBe(SufiFinanceInvoicingErrorCodes.InvoiceNotExpired);
        invoice.Status.ShouldBe(InvoiceStatus.Pending);
    }

    [Fact]
    public void Expire_DueDateEndOfDayTehran_ExpiredAfterMidnightTehranOnDPlus1()
    {
        var invoice = Issued(UserTimeZoneDisplay.EndOfLocalDayAsUtc(Day, Tehran));
        var afterMidnight = new DateTime(2026, 12, 1, 20, 30, 0, DateTimeKind.Utc);

        invoice.Expire(afterMidnight, Guid.NewGuid());
        invoice.Status.ShouldBe(InvoiceStatus.Expired);
    }

    [Fact]
    public void PrintView_FaCulture_DueDateEndOfDay_ShowsSameJalaliDay()
    {
        var stored = UserTimeZoneDisplay.EndOfLocalDayAsUtc(Day, Tehran);
        var printed = InvoicePrintDocument.FormatDate(stored, CultureInfo.GetCultureInfo("fa-IR"), Tehran);

        printed.ShouldBe(SufiMoneyFormat.LocalizeDigits("1405/09/10", CultureInfo.GetCultureInfo("fa-IR")));
    }

    private static Invoice Issued(DateTime due)
    {
        var invoice = new Invoice(Guid.NewGuid(), null, "INV-DUE", Guid.NewGuid(), "IRR", "Due day", due, null, null);
        invoice.ReplaceLines(
            [new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "Item", 1, 1000, 0, null, null, 0)],
            vatEnabled: false,
            vatPercent: 0);
        invoice.Issue(Guid.NewGuid(), due.AddDays(-1), vatEnabled: false, vatPercent: 0);
        return invoice;
    }
}
