using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class InvoiceVatSettingsTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Vat_disabled_at_issue_zeros_tax_and_freezes_flag()
    {
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: false, vatPercent: 10m);

        invoice.VatEnabledAtIssue.ShouldBeFalse();
        invoice.TaxAmount.ShouldBe(0m);
        invoice.TotalAmount.ShouldBe(1_000_000m);
        invoice.LineItems.Single().TaxRate.ShouldBe(0m);
    }

    [Fact]
    public void Vat_nine_percent_applies_to_every_line()
    {
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 9m);

        invoice.VatPercentAtIssue.ShouldBe(9m);
        invoice.TaxAmount.ShouldBe(90_000m);
        invoice.TotalAmount.ShouldBe(1_090_000m);
        invoice.LineItems.Single().TaxRate.ShouldBe(9m);
    }

    [Fact]
    public void Vat_ten_percent_on_one_million_irr_sets_subtotal_tax_and_total()
    {
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 10m);

        invoice.Subtotal.ShouldBe(1_000_000m);
        invoice.TaxAmount.ShouldBe(100_000m);
        invoice.TotalAmount.ShouldBe(1_100_000m);
        invoice.VatPercentAtIssue.ShouldBe(10m);
    }

    [Fact]
    public void Issued_invoice_keeps_frozen_percent_when_setting_changes_new_invoice_uses_new_rate()
    {
        var issued = CreateDraft(1_000_000m);
        issued.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 10m);

        // Host setting later changes to 9% — issued invoice must keep 10.
        issued.VatPercentAtIssue.ShouldBe(10m);
        issued.TaxAmount.ShouldBe(100_000m);

        var next = CreateDraft(1_000_000m);
        next.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 9m);

        next.VatPercentAtIssue.ShouldBe(9m);
        next.TaxAmount.ShouldBe(90_000m);
        next.TotalAmount.ShouldBe(1_090_000m);
    }

    [Fact]
    public void ReplaceLines_on_issued_pending_invoice_keeps_frozen_vat_and_stays_editable()
    {
        // #204: Paid rejects ReplaceLines (see ReplaceLines_on_paid_invoice_throws).
        // Pending (issued) still allows ReplaceLines but freezes VatPercentAtIssue.
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 10m);

        invoice.ReplaceLines(
        [
            new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "X", 1, 500_000m, 0m, null, null, 0)
        ], vatEnabled: true, vatPercent: 9m);

        invoice.VatPercentAtIssue.ShouldBe(10m);
        invoice.TaxAmount.ShouldBe(50_000m);
    }

    [Fact]
    public void Issued_invoice_keeps_frozen_rate_when_lines_replaced()
    {
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 9m);

        var newLine = new InvoiceLineItem(
            Guid.NewGuid(),
            invoice.Id,
            "Renewal",
            1,
            500_000m,
            taxRate: 0m,
            productCode: null,
            unit: null,
            sortOrder: 0);
        invoice.ReplaceLines([newLine], vatEnabled: true, vatPercent: 99m);

        invoice.VatPercentAtIssue.ShouldBe(9m);
        invoice.TaxAmount.ShouldBe(45_000m);
        invoice.LineItems.Single().TaxRate.ShouldBe(9m);
    }

    [Fact]
    public async Task Reader_parses_decimal_invariant_under_fa_IR_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fa-IR");
            var reader = CreateReader(vatEnabled: "true", vatPercent: "9.5");

            var vat = await reader.ReadAsync();

            vat.Enabled.ShouldBeTrue();
            vat.Percent.ShouldBe(9.5m);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task Reader_falls_back_to_setting_default_and_warns_on_invalid_percent()
    {
        var logger = new CapturingLogger();
        var reader = CreateReader(vatEnabled: "true", vatPercent: "abc", logger: logger);

        var vat = await reader.ReadAsync();

        vat.Percent.ShouldBe(10m);
        logger.Warnings.ShouldContain(message => message.Contains("abc", StringComparison.Ordinal));
    }

    [Fact]
    public void ReplaceLines_on_paid_invoice_throws()
    {
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 10m);
        invoice.BeginGatewayPayment(Guid.NewGuid(), Guid.NewGuid(), "Virtual", "pay-1", DateTime.UtcNow);
        invoice.CompleteGatewayPayment(
            invoice.PaymentRequestId!.Value,
            invoice.TotalAmount,
            invoice.CurrencyCode,
            DateTime.UtcNow,
            Guid.NewGuid());

        var exception = Should.Throw<BusinessException>(() =>
            invoice.ReplaceLines(
            [
                new InvoiceLineItem(Guid.NewGuid(), invoice.Id, "X", 1, 1m, 0m, null, null, 0)
            ], vatEnabled: true, vatPercent: 10m));

        exception.Code.ShouldBe(SufiFinanceInvoicingErrorCodes.InvoiceNotEditable);
    }

    [Fact]
    public void Invoice_mapping_includes_frozen_vat_fields()
    {
        var invoice = CreateDraft(1_000_000m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 9m);

        var dto = InvoiceMapping.Map(invoice);

        dto.VatEnabledAtIssue.ShouldBeTrue();
        dto.VatPercentAtIssue.ShouldBe(9m);
        dto.TaxAmount.ShouldBe(90_000m);
    }

    [Fact]
    public async Task EnsureIssuedAsync_twice_with_vat_on_and_request_tax_zero_returns_same_invoice()
    {
        var invoiceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Invoice? stored = null;

        var repository = Substitute.For<IInvoiceRepository>();
        repository
            .FindByExternalReferenceAsync("sub:1", Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => stored);
        repository
            .InsertAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                stored = call.Arg<Invoice>();
                return stored;
            });

        var currencies = Substitute.For<ISufiFinanceCurrencyRepository>();
        currencies.FindByCodeAsync("IRR", Arg.Any<CancellationToken>())
            .Returns(new Currency(Guid.NewGuid(), null, "IRR", "Rial", "IRR", 0));

        var lockHandle = Substitute.For<IAbpDistributedLockHandle>();
        var distributedLock = Substitute.For<IAbpDistributedLock>();
        distributedLock
            .TryAcquireAsync(Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(lockHandle);

        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled).Returns("true");
        settings.GetOrNullAsync(SufiFinanceSettings.VatPercent).Returns("10");

        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "10"));

        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(
            invoiceId,
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            Guid.Parse("55555555-5555-5555-5555-555555555555"));

        var vatReader = new InvoiceVatSettingsReader(
            settings,
            definitions,
            NullLogger<InvoiceVatSettingsReader>.Instance);

        var service = new InvoiceIntegrationService(
            repository,
            currencies,
            guids,
            distributedLock,
            vatReader)
        {
            LazyServiceProvider = LazyProvider()
        };

        var input = new EnsureIssuedInvoiceDto
        {
            CustomerUserId = CustomerId,
            CurrencyCode = "IRR",
            Description = "Growth",
            ExternalReference = "sub:1",
            LineItems =
            [
                new CreateInvoiceLineItemDto
                {
                    Description = "Growth",
                    Quantity = 1,
                    UnitPrice = 1_000_000m,
                    TaxRate = 0m
                }
            ]
        };

        var first = await service.EnsureIssuedAsync(input);
        var second = await service.EnsureIssuedAsync(input);

        first.InvoiceId.ShouldBe(invoiceId);
        second.InvoiceId.ShouldBe(invoiceId);
        first.TotalAmount.ShouldBe(1_100_000m);
        second.TotalAmount.ShouldBe(1_100_000m);
        first.VatPercentAtIssue.ShouldBe(10m);
        stored!.Subtotal.ShouldBe(1_000_000m);
        stored.TaxAmount.ShouldBe(100_000m);
    }

    private static Invoice CreateDraft(decimal unitPrice)
    {
        var id = Guid.NewGuid();
        var invoice = new Invoice(
            id,
            null,
            "INV-TEST",
            CustomerId,
            "IRR",
            "Plan",
            dueDate: null,
            notes: null,
            externalReference: "ext-1");
        invoice.ReplaceLines(
        [
            new InvoiceLineItem(Guid.NewGuid(), id, "Plan", 1, unitPrice, 0m, null, null, 0)
        ], vatEnabled: true, vatPercent: 10m);
        return invoice;
    }

    private static InvoiceVatSettingsReader CreateReader(
        string vatEnabled,
        string vatPercent,
        ILogger<InvoiceVatSettingsReader>? logger = null)
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled).Returns(vatEnabled);
        settings.GetOrNullAsync(SufiFinanceSettings.VatPercent).Returns(vatPercent);

        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "10"));

        return new InvoiceVatSettingsReader(
            settings,
            definitions,
            logger ?? NullLogger<InvoiceVatSettingsReader>.Instance);
    }

    private static Volo.Abp.DependencyInjection.AbpLazyServiceProvider LazyProvider()
    {
        var services = new ServiceCollection();
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns((Guid?)null);
        services.AddSingleton(currentTenant);

        var currentUser = Substitute.For<ICurrentUser>();
        services.AddSingleton(currentUser);

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc));
        services.AddSingleton(clock);

        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        return new Volo.Abp.DependencyInjection.AbpLazyServiceProvider(services.BuildServiceProvider());
    }

    private sealed class CapturingLogger : ILogger<InvoiceVatSettingsReader>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }
}
