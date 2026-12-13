using System.Globalization;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class InvoicePrintTests
{
    [Fact]
    public void Print_setting_defaults_off_and_is_visible_to_the_client()
    {
        var context = new RecordingSettingDefinitionContext();
        new SufiFinanceSettingDefinitionProvider().Define(context);

        var print = context.GetOrNull(SufiFinanceSettings.InvoicePrintEnabled);
        var vat = context.GetOrNull(SufiFinanceSettings.VatEnabled);
        print.ShouldNotBeNull();
        vat.ShouldNotBeNull();
        print!.DefaultValue.ShouldBe("false");
        print.IsVisibleToClients.ShouldBeTrue();
        print.Name.ShouldBe("SufiFinance.Invoices.Print.Enabled");
        print.Providers.SequenceEqual(vat!.Providers).ShouldBeTrue();
        context.GetAll().Count(item => item.Name == SufiFinanceSettings.InvoicePrintEnabled).ShouldBe(1);
    }

    [Fact]
    public void Print_vat_uses_the_stored_invoice_and_ignores_the_current_setting()
    {
        var line = InvoicePrintDocument.Vat(new InvoiceDto
        {
            VatEnabledAtIssue = true,
            VatPercentAtIssue = 10m,
            TaxAmount = 100_000m,
            Subtotal = 1_000_000m,
            TotalAmount = 1_100_000m
        });

        line.Enabled.ShouldBeTrue();
        line.Percent.ShouldBe(10m);
        line.TaxAmount.ShouldBe(100_000m);
        line.Subtotal.ShouldBe(1_000_000m);
        line.TotalAmount.ShouldBe(1_100_000m);
    }

    [Fact]
    public void Persian_dates_are_numeric_Jalali_and_other_cultures_stay_gregorian()
    {
        var instant = new DateTime(2024, 3, 20, 0, 0, 0, DateTimeKind.Utc);

        InvoicePrintDocument.FormatDate(instant, CultureInfo.GetCultureInfo("en"), TimeZoneInfo.Utc)
            .ShouldBe("2024-03-20");
        InvoicePrintDocument.FormatDate(instant, CultureInfo.GetCultureInfo("fa"), TimeZoneInfo.Utc)
            .ShouldBe("۱۴۰۳/۰۱/۰۱");
        InvoicePrintDocument.FormatDate(null, CultureInfo.GetCultureInfo("en"), TimeZoneInfo.Utc)
            .ShouldBe(string.Empty);
    }

    [Fact]
    public void Direction_follows_the_culture_and_an_unknown_zone_stays_utc()
    {
        InvoicePrintDocument.IsRightToLeft(CultureInfo.GetCultureInfo("fa-IR")).ShouldBeTrue();
        InvoicePrintDocument.IsRightToLeft(CultureInfo.GetCultureInfo("en-US")).ShouldBeFalse();
        InvoicePrintDocument.ResolveTimeZone(null).ShouldBe(TimeZoneInfo.Utc);
        InvoicePrintDocument.ResolveTimeZone(" ").ShouldBe(TimeZoneInfo.Utc);
        InvoicePrintDocument.ResolveTimeZone("Not/ARealZone").ShouldBe(TimeZoneInfo.Utc);
        InvoicePrintDocument.IsEnabled("true").ShouldBeTrue();
        InvoicePrintDocument.IsEnabled("TRUE").ShouldBeTrue();
        InvoicePrintDocument.IsEnabled(" false ").ShouldBeFalse();
        InvoicePrintDocument.IsEnabled(null).ShouldBeFalse();
    }

    private sealed class RecordingSettingDefinitionContext : ISettingDefinitionContext
    {
        private readonly List<SettingDefinition> _definitions = [];

        public SettingDefinition? GetOrNull(string name) =>
            _definitions.FirstOrDefault(item => item.Name == name);

        public IReadOnlyList<SettingDefinition> GetAll() => _definitions;

        public void Add(params SettingDefinition[] definitions) => _definitions.AddRange(definitions);
    }
}
