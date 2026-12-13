using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using Volo.Abp;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// sufi-chain#408: AI Credits are priced in USD (1 credit = 1 USD) and settled in IRR with the host's manual
/// USD rate. These tests cover the acceptance criteria that were not pinned by a test yet: pay-time conversion
/// uses the current manual rate, the payment fails with a clear error when no rate is set, and the rate/amounts
/// stay frozen once the invoice is paid.
/// </summary>
public class AiCreditUsdRateConversionTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Pay_time_uses_the_current_manual_usd_to_irr_rate()
    {
        var repricer = CreateRepricer(usdToIrr: 600_000m);
        var invoice = CreatePendingCreditInvoice(credits: 5m);

        await repricer.RepricePendingAsync(invoice);

        var line = invoice.LineItems.Single();
        line.FxRate.ShouldBe((decimal?)600_000m);
        line.UnitPrice.ShouldBe(600_000m);
        invoice.TotalAmount.ShouldBe(5m * 600_000m);
    }

    [Fact]
    public async Task Payment_fails_with_a_clear_error_when_no_manual_rate_is_set()
    {
        var repricer = CreateRepricer(usdToIrr: null);
        var invoice = CreatePendingCreditInvoice(credits: 5m);

        var exception = await Should.ThrowAsync<BusinessException>(() => repricer.RepricePendingAsync(invoice));

        exception.Code.ShouldBe("SufiSaas:AiCreditRateMissing");
        exception.Data["FromCurrency"]!.ToString().ShouldBe(SufiFinanceCurrencyCodes.Usd);
        exception.Data["ToCurrency"]!.ToString().ShouldBe(SufiFinanceCurrencyCodes.Irr);
        exception.Data["CurrencyCode"]!.ToString().ShouldBe(SufiFinanceCurrencyCodes.Irr);
    }

    [Fact]
    public async Task A_later_rate_change_does_not_alter_a_paid_invoice()
    {
        var invoice = CreatePendingCreditInvoice(credits: 5m);
        await CreateRepricer(usdToIrr: 600_000m).RepricePendingAsync(invoice);
        invoice.RecordWalletPayment(Guid.NewGuid(), Guid.NewGuid(), "pay-1", Now, Guid.NewGuid());
        invoice.Status.ShouldBe(InvoiceStatus.Paid);

        var frozenRate = invoice.LineItems.Single().FxRate;
        var frozenUnitPrice = invoice.LineItems.Single().UnitPrice;
        var frozenTotal = invoice.TotalAmount;
        frozenRate.ShouldBe((decimal?)600_000m);

        // The host raises the rate to 700,000; a paid invoice is never repriced, so nothing changes.
        await CreateRepricer(usdToIrr: 700_000m).RepricePendingAsync(invoice);

        invoice.LineItems.Single().FxRate.ShouldBe(frozenRate);
        invoice.LineItems.Single().UnitPrice.ShouldBe(frozenUnitPrice);
        invoice.TotalAmount.ShouldBe(frozenTotal);
        var payment = invoice.PaymentAttempts.Single();
        payment.FxRate.ShouldBe(frozenRate);
        payment.OriginalCurrencyCode.ShouldBe(SufiFinanceCurrencyCodes.Usd);
        payment.OriginalAmount.ShouldBe(5m);
        payment.SettledAmount.ShouldBe(frozenTotal);

        // A new invoice issued after the change picks up the new rate.
        var next = CreatePendingCreditInvoice(credits: 5m);
        await CreateRepricer(usdToIrr: 700_000m).RepricePendingAsync(next);
        next.LineItems.Single().FxRate.ShouldBe((decimal?)700_000m);
        next.TotalAmount.ShouldBe(5m * 700_000m);
    }

    [Fact]
    public async Task Irr_unit_price_ceils_to_the_next_whole_rial()
    {
        // sufi-chain#204 is still open. Until an accountant confirms another rule, IRR ceilings to a whole rial.
        var repricer = CreateRepricer(usdToIrr: 600_000.2m);
        var invoice = CreatePendingCreditInvoice(credits: 5m);

        await repricer.RepricePendingAsync(invoice);

        invoice.LineItems.Single().FxRate.ShouldBe((decimal?)600_000.2m);
        invoice.LineItems.Single().UnitPrice.ShouldBe(600_001m);
        invoice.TotalAmount.ShouldBe(5m * 600_001m);
        IrrSettlement.RoundUnitPrice(1m, 600_000.2m).ShouldBe(600_001m);
    }

    [Fact]
    public void A_credit_line_keeps_the_original_usd_amount_beside_the_irr_amount()
    {
        var invoice = CreatePendingCreditInvoice(credits: 5m);

        var line = invoice.LineItems.Single();

        line.OriginalCurrencyCode.ShouldBe(SufiFinanceCurrencyCodes.Usd);
        line.OriginalUnitPrice.ShouldBe(1m);
        line.Quantity.ShouldBe(5m);
    }

    [Fact]
    public async Task Conversion_passes_through_irt_times_ten_when_only_a_toman_rate_exists()
    {
        var rates = Substitute.For<IExchangeRateLookup>();
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((decimal?)null);
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irt, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(60_000m);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);

        var invoice = CreatePendingCreditInvoice(credits: 5m);
        await new InvoiceFxRepricer(rates, clock, HostBillingOptions()).RepricePendingAsync(invoice);

        // 60,000 toman per USD → 600,000 rial per USD.
        invoice.LineItems.Single().FxRate.ShouldBe((decimal?)600_000m);
        invoice.TotalAmount.ShouldBe(5m * 600_000m);
    }

    [Fact]
    public async Task A_tenant_rate_does_not_price_a_host_billed_invoice()
    {
        var rates = Substitute.For<IExchangeRateLookup>();
        rates.FindHostManualUsableRateAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((decimal?)null);
        rates.FindManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(1m);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        var invoice = CreatePendingCreditInvoice(credits: 5m);

        var exception = await Should.ThrowAsync<BusinessException>(() =>
            new InvoiceFxRepricer(rates, clock, HostBillingOptions()).RepricePendingAsync(invoice));

        exception.Code.ShouldBe("SufiSaas:AiCreditRateMissing");
        await rates.DidNotReceive().FindManualUsableRateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_tenant_rate_never_overrides_the_host_rate_on_a_host_billed_invoice()
    {
        var rates = Substitute.For<IExchangeRateLookup>();
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(600_000m);
        rates.FindManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(1m);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        var invoice = CreatePendingCreditInvoice(credits: 5m);

        await new InvoiceFxRepricer(rates, clock, HostBillingOptions()).RepricePendingAsync(invoice);

        invoice.LineItems.Single().FxRate.ShouldBe((decimal?)600_000m);
        await rates.DidNotReceive().FindManualUsableRateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_subscription_invoice_uses_the_host_rate()
    {
        var rates = Substitute.For<IExchangeRateLookup>();
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(500_000m);
        rates.FindManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(1m);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        var invoice = CreatePendingCreditInvoice(credits: 2m, externalReference: "SufiSaas:Subscription:sub:plan");

        await new InvoiceFxRepricer(rates, clock, HostBillingOptions()).RepricePendingAsync(invoice);

        invoice.LineItems.Single().FxRate.ShouldBe((decimal?)500_000m);
        await rates.DidNotReceive().FindManualUsableRateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_tenant_customer_invoice_keeps_the_tenant_rate()
    {
        var rates = Substitute.For<IExchangeRateLookup>();
        rates.FindManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(1m);
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd, SufiFinanceCurrencyCodes.Irr, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(600_000m);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);
        var invoice = CreatePendingCreditInvoice(credits: 5m, externalReference: "tenant-order:1");

        await new InvoiceFxRepricer(rates, clock, HostBillingOptions()).RepricePendingAsync(invoice);

        invoice.LineItems.Single().FxRate.ShouldBe((decimal?)1m);
        await rates.DidNotReceive().FindHostManualUsableRateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    private static InvoiceFxRepricer CreateRepricer(decimal? usdToIrr)
    {
        var rates = Substitute.For<IExchangeRateLookup>();
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd,
                SufiFinanceCurrencyCodes.Irr,
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(usdToIrr);
        // The repricer also probes the USD→IRT indirect path; keep it empty so the tests are deterministic.
        rates.FindHostManualUsableRateAsync(
                SufiFinanceCurrencyCodes.Usd,
                SufiFinanceCurrencyCodes.Irt,
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns((decimal?)null);

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Now);

        return new InvoiceFxRepricer(rates, clock, HostBillingOptions());
    }

    private static IOptions<HostBilledInvoiceFxOptions> HostBillingOptions()
    {
        var options = new HostBilledInvoiceFxOptions
        {
            MissingRateErrorCode = "SufiSaas:AiCreditRateMissing"
        };
        options.ExternalReferencePrefixes.Add("SufiSaas:AiCredits:");
        options.ExternalReferencePrefixes.Add("SufiSaas:Subscription:");
        var snapshot = Substitute.For<IOptions<HostBilledInvoiceFxOptions>>();
        snapshot.Value.Returns(options);
        return snapshot;
    }

    private static Invoice CreatePendingCreditInvoice(decimal credits, string externalReference = "SufiSaas:AiCredits:ref")
    {
        var id = Guid.NewGuid();
        var invoice = new Invoice(
            id,
            Guid.NewGuid(),
            "INV-AIC-1",
            Guid.NewGuid(),
            SufiFinanceCurrencyCodes.Irr,
            "AI Credits purchase (non-refundable)",
            null,
            null,
            externalReference);
        invoice.ReplaceLines(
        [
            new InvoiceLineItem(
                Guid.NewGuid(),
                id,
                "AI Credits",
                credits,
                1m,
                0m,
                "AI-CREDIT-PURCHASE",
                "cr",
                0,
                SufiFinanceCurrencyCodes.Usd,
                1m)
        ], vatEnabled: false, vatPercent: 0m);
        invoice.Issue(Guid.NewGuid(), Now, vatEnabled: false, vatPercent: 0m);
        invoice.Status.ShouldBe(InvoiceStatus.Pending);
        return invoice;
    }
}
