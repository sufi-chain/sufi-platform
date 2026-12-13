using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using Volo.Abp.Data;
using SufiChain.SufiPlatform.SufiFinance.Payments.Controllers;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// App-level billing flows through the real payment, invoice, and wallet services.
/// ZarinPal is the sandbox script in <see cref="ZarinPalSandboxScript"/> (fake HTTP, fake merchant).
/// Flows that have no application service yet (paid signup provisioning, proration, renewal
/// auto-pay, past due, suspend, reactivate) are not invented here.
/// </summary>
public class ZarinPalSandboxBillingTests : AbpIntegratedTest<ZarinPalSandboxTestModule>
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid TenantA = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");

    private const string ProviderKey = ShaparakZarinPalPaymentProvider.ProviderKey;

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public ZarinPalSandboxBillingTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(
            SufiFinancePaymentsPermissions.Default,
            SufiFinancePaymentsPermissions.Admin,
            SufiFinancePaymentsPermissions.ManageGateways,
            SufiFinancePaymentsPermissions.Refund,
            SufiFinanceInvoicingPermissions.Default,
            SufiFinanceInvoicingPermissions.Admin,
            SufiFinanceInvoicingPermissions.Create,
            SufiFinanceInvoicingPermissions.ManageLifecycle,
            SufiFinanceWalletsPermissions.Default,
            SufiFinanceWalletsPermissions.Admin,
            SufiFinanceWalletsPermissions.ManualCredit);
    }

    [Fact]
    public async Task Pay_first_invoice_completes_on_the_sandbox_and_keeps_the_frozen_total()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        var invoice = await IssueInvoiceAsync(null, 1_000_000m, "STARTER yearly");
        invoice.VatPercentAtIssue.ShouldBe(10m);
        invoice.TotalAmount.ShouldBe(1_100_000m);

        PaymentDto payment;
        using (As(null))
        {
            payment = await GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
            {
                GatewayConfigId = gatewayId,
                IdempotencyKey = "signup-pay",
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
        }

        payment.Status.ShouldBe(PaymentStatus.Redirected);
        payment.Transport.ShouldNotBeNull();
        payment.Transport!.Url.ShouldNotBeNull();
        payment.Transport.Url.ShouldStartWith("https://sandbox.zarinpal.com/pg/StartPay/");
        payment.PublicOrigin.ShouldBe("https://console.example");

        var request = Script.Calls.Single(call => call.Url.Contains("/payment/request.json", StringComparison.Ordinal));
        request.Url.ShouldStartWith(ZarinPalSandboxScript.SandboxHost);
        request.Body.ShouldContain(ZarinPalSandboxScript.FakeMerchantId);
        request.Body.ShouldContain("1100000");
        request.Body.ShouldContain("https://console.example/api/finance/payments/callback/");
        request.Authorization.ShouldBeNull();

        var completed = await CallbackAsync(payment.Id, "console.example");
        completed.Status.ShouldBe(PaymentStatus.Completed);
        completed.PublicOrigin.ShouldBe("https://console.example");

        var replay = await CallbackAsync(payment.Id, "console.example");
        replay.Status.ShouldBe(PaymentStatus.Completed);
        Script.Calls.Count(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal)).ShouldBe(1);
        AssertSandboxOnly();

        using (As(null))
        {
            var paid = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            paid.Status.ShouldBe(InvoiceStatus.Paid);
            paid.TotalAmount.ShouldBe(1_100_000m);
            paid.VatPercentAtIssue.ShouldBe(10m);
        }
    }

    [Fact]
    public async Task Wallet_top_up_on_the_sandbox_then_pays_the_invoice_from_the_balance()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        PaymentDto topUp;
        using (As(null))
        {
            topUp = await GetRequiredService<IPaymentAppService>().CreateAsync(new CreatePaymentDto
            {
                Amount = 1_100_000m,
                CurrencyCode = "IRR",
                GatewayConfigId = gatewayId,
                IdempotencyKey = "wallet-top-up",
                LinkedEntityType = "WalletTopUp",
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
        }

        (await CallbackAsync(topUp.Id, "console.example")).Status.ShouldBe(PaymentStatus.Completed);
        AssertSandboxOnly();

        using (As(null))
        {
            var wallet = await GetRequiredService<IWalletAppService>().GetListAsync(new GetWalletsInput
            {
                CurrencyCode = "IRR",
                MaxResultCount = 10
            });
            wallet.Items.Single().AvailableBalance.ShouldBe(1_100_000m);

            var invoice = await IssueInvoiceAsync(null, 1_000_000m, "wallet pay");
            var paid = await GetRequiredService<IInvoiceAppService>().PayWithWalletAsync(invoice.Id, new PayInvoiceWithWalletDto
            {
                IdempotencyKey = "wallet-pay"
            });
            paid.Status.ShouldBe(InvoiceStatus.Paid);
            paid.TotalAmount.ShouldBe(1_100_000m);

            var after = await GetRequiredService<IWalletAppService>().GetAsync(wallet.Items.Single().Id);
            after.AvailableBalance.ShouldBe(0m);
        }
    }

    [Fact]
    public async Task Full_refund_uses_the_sandbox_refund_endpoint_and_the_fake_token()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        var payment = await PayInvoiceAsync(gatewayId, 250_000m, "refund-invoice", "refund-pay");
        (await CallbackAsync(payment.Id, "console.example")).Status.ShouldBe(PaymentStatus.Completed);

        PaymentDto refunded;
        using (As(null))
        {
            refunded = await GetRequiredService<IAdminPaymentAppService>().RefundAsync(payment.Id, new RefundPaymentDto
            {
                Reason = "sandbox harness refund"
            });
        }

        refunded.Status.ShouldBe(PaymentStatus.Refunded);
        var refund = Script.Calls.Single(call => call.Url.Contains("/payment/refund.json", StringComparison.Ordinal));
        refund.Url.ShouldBe("https://sandbox.zarinpal.com/pg/v4/payment/refund.json");
        refund.Body.ShouldContain(ZarinPalSandboxScript.FakeMerchantId);
        refund.Authorization.ShouldBe("Bearer " + ZarinPalSandboxScript.FakeRefundToken);
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Issued_invoice_keeps_frozen_vat_when_the_percent_changes()
    {
        var first = await IssueInvoiceAsync(null, 1_000_000m, "vat-10");
        first.VatEnabledAtIssue.ShouldBeTrue();
        first.VatPercentAtIssue.ShouldBe(10m);
        first.TaxAmount.ShouldBe(100_000m);
        first.TotalAmount.ShouldBe(1_100_000m);

        GetRequiredService<HarnessSettings>().Set(SufiFinanceSettings.VatPercent, "9");

        using (As(null))
        {
            var unchanged = await GetRequiredService<IAdminInvoiceAppService>().GetAsync(first.Id);
            unchanged.VatPercentAtIssue.ShouldBe(10m);
            unchanged.TaxAmount.ShouldBe(100_000m);
            unchanged.TotalAmount.ShouldBe(1_100_000m);
        }

        var second = await IssueInvoiceAsync(null, 1_000_000m, "vat-9");
        second.VatPercentAtIssue.ShouldBe(9m);
        second.TaxAmount.ShouldBe(90_000m);
        second.TotalAmount.ShouldBe(1_090_000m);

        GetRequiredService<HarnessSettings>().Set(SufiFinanceSettings.VatEnabled, "false");
        var third = await IssueInvoiceAsync(null, 1_000_000m, "vat-off");
        third.VatEnabledAtIssue.ShouldBeFalse();
        third.TaxAmount.ShouldBe(0m);
        third.TotalAmount.ShouldBe(1_000_000m);
    }

    [Fact]
    public async Task Print_read_keeps_stored_vat_after_the_setting_changes_and_another_tenant_is_denied()
    {
        var invoice = await IssueInvoiceAsync(TenantA, 1_000_000m, "print-vat");
        invoice.VatPercentAtIssue.ShouldBe(10m);
        invoice.TaxAmount.ShouldBe(100_000m);

        var settings = GetRequiredService<HarnessSettings>();
        settings.Set(SufiFinanceSettings.VatPercent, "9");
        settings.Set(SufiFinanceSettings.VatEnabled, "false");
        try
        {
            using (As(TenantA))
            {
                var read = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
                var line = InvoicePrintDocument.Vat(read);
                line.Enabled.ShouldBeTrue();
                line.Percent.ShouldBe(10m);
                line.TaxAmount.ShouldBe(100_000m);
                line.TotalAmount.ShouldBe(1_100_000m);
            }

            using (As(TenantB))
            {
                await Should.ThrowAsync<EntityNotFoundException>(() =>
                    GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id));
                await Should.ThrowAsync<EntityNotFoundException>(() =>
                    GetRequiredService<IAdminInvoiceAppService>().GetAsync(invoice.Id));
            }
        }
        finally
        {
            settings.Set(SufiFinanceSettings.VatPercent, "10");
            settings.Set(SufiFinanceSettings.VatEnabled, "true");
        }
    }

    [Fact]
    public async Task Callback_uses_the_verified_tenant_origin_and_rejects_another_host()
    {
        Domains.Set(TenantA, "shop-a.example");
        Domains.Set(TenantB, "shop-b.example");
        var gatewayId = await CreateSandboxGatewayAsync(TenantA);
        var payment = await PayInvoiceAsync(gatewayId, 100_000m, "tenant invoice", "tenant-pay", TenantA);

        payment.PublicOrigin.ShouldBe("https://shop-a.example");
        var request = Script.Calls.Single(call => call.Url.Contains("/payment/request.json", StringComparison.Ordinal));
        request.Body.ShouldContain("https://shop-a.example/api/finance/payments/callback/");

        await Should.ThrowAsync<EntityNotFoundException>(() => CallbackAsync(payment.Id, "shop-b.example"));
        await Should.ThrowAsync<EntityNotFoundException>(() => CallbackAsync(payment.Id, "evil.example"));
        Script.Calls.ShouldNotContain(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal));

        var completed = await CallbackAsync(payment.Id, "shop-a.example");
        completed.Status.ShouldBe(PaymentStatus.Completed);
        completed.PublicOrigin.ShouldBe("https://shop-a.example");
        Script.Calls.Count(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal)).ShouldBe(1);

        var token = await CallbackTokenAsync(payment.Id, TenantA);
        var http = new DefaultHttpContext();
        http.Request.Method = "GET";
        http.Request.Host = new HostString("shop-a.example");
        http.Request.QueryString = new QueryString("?Status=OK&Authority=" + payment.GatewayReference);
        var controller = new PaymentCallbackController(GetRequiredService<IPaymentCallbackAppService>())
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
        var result = await controller.GetAsync(ProviderKey, token);
        var redirect = result.ShouldBeOfType<RedirectResult>();
        redirect.Url.ShouldBe("https://shop-a.example/panel/portal/finance/payment/result");
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Absolute_payer_redirect_is_rejected_before_sandbox_is_called()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        var invoice = await IssueInvoiceAsync(null, 10_000m, "redirect");

        using (As(null))
        {
            var exception = await Should.ThrowAsync<Volo.Abp.BusinessException>(() =>
                GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
                {
                    GatewayConfigId = gatewayId,
                    IdempotencyKey = "bad-redirect",
                    PayerRedirectUri = "https://evil.example/phish"
                }));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.InvalidPayerRedirectUri);
        }

        Script.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Production_gateway_is_not_offered_or_charged_when_only_sandbox_is_allowed()
    {
        Guid productionId;
        using (As(null))
        {
            var input = Gateway("Production ZarinPal", GatewayEnvironment.Production);
            input.IsActive = false;
            var created = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(input);
            productionId = created.Id;
            var stored = await GetRequiredService<IGatewayConfigRepository>().GetAsync(productionId);
            stored.Activate();
            await GetRequiredService<IGatewayConfigRepository>().UpdateAsync(stored, autoSave: true);

            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IAdminGatewayConfigAppService>().SetActiveAsync(productionId, true));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);

            (await GetRequiredService<IPaymentAppService>().GetCompatibleGatewaysAsync("IRR"))
                .ShouldNotContain(gateway => gateway.Id == productionId);

            var charge = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IPaymentAppService>().CreateAsync(Payment(productionId, 10_000m, "prod-blocked")));
            charge.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
        }

        Script.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_tenant_cannot_read_another_tenants_payment_invoice_or_gateway()
    {
        Domains.Set(TenantA, "shop-a.example");
        Domains.Set(TenantB, "shop-b.example");
        var gatewayId = await CreateSandboxGatewayAsync(TenantA);
        var invoice = await IssueInvoiceAsync(TenantA, 10_000m, "isolated");
        var payment = await PayInvoiceAsync(gatewayId, 10_000m, "isolated", "isolated-pay", TenantA);

        using (As(TenantB))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                GetRequiredService<IPaymentAppService>().GetAsync(payment.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                GetRequiredService<IAdminInvoiceAppService>().GetAsync(invoice.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                GetRequiredService<IAdminGatewayConfigAppService>().GetAsync(gatewayId));

            (await GetRequiredService<IAdminPaymentAppService>().GetListAsync(new GetPaymentsInput { MaxResultCount = 50 }))
                .Items.ShouldBeEmpty();
            (await GetRequiredService<IAdminGatewayConfigAppService>().GetListAsync(new GetGatewayConfigsInput { MaxResultCount = 50 }))
                .Items.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task Editing_the_description_keeps_the_plaintext_merchant_id_and_the_sandbox()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        using (As(null))
        {
            var gateways = GetRequiredService<IAdminGatewayConfigAppService>();
            var current = await gateways.GetAsync(gatewayId);
            current.Parameters["MerchantId"].ShouldBe(ZarinPalSandboxScript.FakeMerchantId);
            current.Parameters["AuthorizationToken"].ShouldBe(GatewayMapping.MaskedSecret);

            var updated = await gateways.UpdateAsync(gatewayId, new SaveGatewayConfigDto
            {
                Name = current.Name,
                ProviderKey = ProviderKey,
                IsActive = true,
                TimeoutMinutes = 20,
                Environment = GatewayEnvironment.Sandbox,
                SupportedCurrencyCodes = ["IRR"],
                Parameters = new Dictionary<string, string?>
                {
                    ["MerchantId"] = ZarinPalSandboxScript.FakeMerchantId,
                    ["AuthorizationToken"] = GatewayMapping.MaskedSecret,
                    ["Description"] = "edited description"
                }
            });
            updated.Parameters["MerchantId"].ShouldBe(ZarinPalSandboxScript.FakeMerchantId);
            updated.Parameters["AuthorizationToken"].ShouldBe(GatewayMapping.MaskedSecret);
            updated.Parameters["Description"].ShouldBe("edited description");
        }

        var payment = await PayInvoiceAsync(gatewayId, 20_000m, "after edit", "after-edit");
        (await CallbackAsync(payment.Id, "console.example")).Status.ShouldBe(PaymentStatus.Completed);
        Script.Calls.ShouldAllBe(call => call.Url.StartsWith(ZarinPalSandboxScript.SandboxHost, StringComparison.Ordinal));
        Script.Calls.ShouldAllBe(call => call.Body.Contains(ZarinPalSandboxScript.FakeMerchantId, StringComparison.Ordinal));
        Script.Calls.ShouldAllBe(call => call.Body.Contains(ZarinPalSandboxScript.FakeRefundToken, StringComparison.Ordinal) == false);
    }

    [Fact]
    public async Task Nok_callback_fails_the_payment_returns_to_the_result_page_and_keeps_the_invoice_payable()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        var (invoice, payment) = await StartInvoicePaymentAsync(gatewayId, "cancel-1");
        payment.Status.ShouldBe(PaymentStatus.Redirected);
        payment.PayerRedirectUri.ShouldBe("/panel/portal/finance/invoices");

        using (As(null))
        {
            var waiting = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            waiting.Status.ShouldBe(InvoiceStatus.WaitingForPayment);
            var blocked = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
                {
                    GatewayConfigId = gatewayId,
                    IdempotencyKey = "cancel-1-blocked",
                    PayerRedirectUri = "/panel/portal/finance/invoices"
                }));
            blocked.Code.ShouldBe(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
        }

        var failed = await CallbackAsync(payment.Id, "console.example", "NOK");
        failed.Status.ShouldBe(PaymentStatus.Failed);
        failed.FailureReason.ShouldBe("Payments:Provider:ZarinPal:CallbackRejected");
        VerifyCalls().ShouldBe(0);

        var replay = await CallbackAsync(payment.Id, "console.example", "NOK");
        replay.Status.ShouldBe(PaymentStatus.Failed);
        VerifyCalls().ShouldBe(0);

        var laterOk = await CallbackAsync(payment.Id, "console.example", "OK");
        laterOk.Status.ShouldBe(PaymentStatus.Failed);
        laterOk.Status.ShouldNotBe(PaymentStatus.Completed);
        VerifyCalls().ShouldBe(0);

        using (As(null))
        {
            var payable = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            payable.Status.ShouldBe(InvoiceStatus.Pending);
            payable.PaymentRequestId.ShouldBeNull();
            payable.PaymentAttempts.ShouldContain(attempt => attempt.PaymentRequestId == payment.Id && !attempt.Succeeded);

            var retry = await GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
            {
                GatewayConfigId = gatewayId,
                IdempotencyKey = "cancel-1-retry",
                PayerRedirectUri = "/panel/portal/finance/invoices"
            });
            retry.Id.ShouldNotBe(payment.Id);
            retry.GatewayReference.ShouldNotBe(payment.GatewayReference);
            retry.Status.ShouldBe(PaymentStatus.Redirected);
        }

        var token = await CallbackTokenAsync(payment.Id, null);
        var http = new DefaultHttpContext();
        http.Request.Method = "GET";
        http.Request.Host = new HostString("console.example");
        http.Request.QueryString = new QueryString("?Status=NOK&Authority=" + payment.GatewayReference);
        var controller = new PaymentCallbackController(GetRequiredService<IPaymentCallbackAppService>())
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
        var redirect = (await controller.GetAsync(ProviderKey, token)).ShouldBeOfType<RedirectResult>();
        redirect.Url.ShouldBe("https://console.example/panel/portal/finance/payment/result?tracking=" + payment.TrackingNumber);
        redirect.Url.ShouldNotContain("NOK");
        redirect.Url.ShouldNotContain(payment.GatewayReference!);
        redirect.Url.ShouldNotContain("/invoices");
        VerifyCalls().ShouldBe(0);

        using (As(null))
        {
            var duringRetry = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            duringRetry.Status.ShouldBe(InvoiceStatus.WaitingForPayment);
        }

        AssertSandboxOnly();
    }

    [Fact]
    public async Task Successful_retry_after_cancel_pays_the_invoice_once()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        var (invoice, first) = await StartInvoicePaymentAsync(gatewayId, "retry-pay");
        (await CallbackAsync(first.Id, "console.example", "NOK")).Status.ShouldBe(PaymentStatus.Failed);

        PaymentDto retry;
        using (As(null))
        {
            retry = await GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
            {
                GatewayConfigId = gatewayId,
                IdempotencyKey = "retry-pay-2",
                PayerRedirectUri = "/panel/portal/finance/invoices"
            });
        }

        retry.GatewayReference.ShouldNotBe(first.GatewayReference);
        var paid = await CallbackAsync(retry.Id, "console.example");
        paid.Status.ShouldBe(PaymentStatus.Completed);
        var verifies = VerifyCalls();
        verifies.ShouldBe(1);

        var replay = await CallbackAsync(retry.Id, "console.example");
        replay.Status.ShouldBe(PaymentStatus.Completed);
        VerifyCalls().ShouldBe(verifies);

        using (As(null))
        {
            var invoiceAfter = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            invoiceAfter.Status.ShouldBe(InvoiceStatus.Paid);
            invoiceAfter.PaymentAttempts.Count(attempt => attempt.Succeeded).ShouldBe(1);
        }

        AssertSandboxOnly();
    }

    [Fact]
    public async Task Forged_authority_and_amount_mismatch_never_mark_the_invoice_paid()
    {
        var gatewayId = await CreateSandboxGatewayAsync(null);
        var (invoice, payment) = await StartInvoicePaymentAsync(gatewayId, "forged");

        var forged = await CallbackAsync(payment.Id, "console.example", "OK", "forged-authority");
        forged.Status.ShouldBe(PaymentStatus.Failed);
        forged.FailureReason.ShouldBe("Payments:Provider:ZarinPal:AuthorityMismatch");
        VerifyCalls().ShouldBe(0);

        using (As(null))
        {
            var payable = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            payable.Status.ShouldBe(InvoiceStatus.Pending);
            payable.Status.ShouldNotBe(InvoiceStatus.Paid);
        }

        var (secondInvoice, second) = await StartInvoicePaymentAsync(gatewayId, "mismatch");
        Script.VerifyCode = -50;
        try
        {
            var mismatched = await CallbackAsync(second.Id, "console.example");
            mismatched.Status.ShouldBe(PaymentStatus.Failed);
            mismatched.Status.ShouldNotBe(PaymentStatus.Completed);
            mismatched.FailureReason.ShouldBe("Payments:Provider:ZarinPal:AmountMismatch");
            VerifyCalls().ShouldBe(1);
        }
        finally
        {
            Script.VerifyCode = 100;
        }

        using (As(null))
        {
            var unpaid = await GetRequiredService<IInvoiceAppService>().GetAsync(secondInvoice.Id);
            unpaid.Status.ShouldBe(InvoiceStatus.Pending);
        }

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            GetRequiredService<IPaymentCallbackAppService>().ProcessAsync(ProviderKey, new PaymentCallbackDto
            {
                CallbackToken = "unknown-authority-token",
                RequestHost = "console.example",
                Values = new Dictionary<string, string> { ["Status"] = "OK", ["Authority"] = "nope" }
            }));
    }

    [Fact]
    public async Task Another_tenant_cannot_retry_a_cancelled_invoice()
    {
        Domains.Set(TenantA, "shop-a.example");
        Domains.Set(TenantB, "shop-b.example");
        var gatewayId = await CreateSandboxGatewayAsync(TenantA);
        var (invoice, payment) = await StartInvoicePaymentAsync(gatewayId, "tenant-cancel", tenantId: TenantA);

        await Should.ThrowAsync<EntityNotFoundException>(() => CallbackAsync(payment.Id, "shop-b.example", "NOK"));
        VerifyCalls().ShouldBe(0);

        using (As(TenantA))
        {
            (await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id)).Status
                .ShouldBe(InvoiceStatus.WaitingForPayment);
        }

        (await CallbackAsync(payment.Id, "shop-a.example", "NOK")).Status.ShouldBe(PaymentStatus.Failed);

        using (As(TenantB))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
                {
                    GatewayConfigId = gatewayId,
                    IdempotencyKey = "tenant-b-retry",
                    PayerRedirectUri = "/panel/portal/finance/invoices"
                }));
        }

        using (As(TenantA))
        {
            var payable = await GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id);
            payable.Status.ShouldBe(InvoiceStatus.Pending);
            var retry = await GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
            {
                GatewayConfigId = gatewayId,
                IdempotencyKey = "tenant-a-retry",
                PayerRedirectUri = "/panel/portal/finance/invoices"
            });
            retry.GatewayReference.ShouldNotBe(payment.GatewayReference);
        }
    }

    private ZarinPalSandboxScript Script => GetRequiredService<ZarinPalSandboxScript>();
    private HarnessTenantDomains Domains => GetRequiredService<HarnessTenantDomains>();

    private void AssertSandboxOnly()
    {
        Script.Calls.ShouldNotBeEmpty();
        Script.Calls.ShouldAllBe(call => call.Url.StartsWith(ZarinPalSandboxScript.SandboxHost, StringComparison.Ordinal));
        Script.Calls.ShouldAllBe(call => !call.Url.Contains("://api.zarinpal.com", StringComparison.Ordinal));
    }

    private async Task<Guid> CreateSandboxGatewayAsync(Guid? tenantId)
    {
        using (As(tenantId))
        {
            var created = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(Gateway(
                "Sandbox ZarinPal",
                GatewayEnvironment.Sandbox));
            return created.Id;
        }
    }

    private static SaveGatewayConfigDto Gateway(string name, GatewayEnvironment environment) => new()
    {
        Name = name,
        ProviderKey = ProviderKey,
        IsActive = true,
        TimeoutMinutes = 20,
        SortOrder = 0,
        Environment = environment,
        SupportedCurrencyCodes = ["IRR"],
        Parameters = new Dictionary<string, string?>
        {
            [ShaparakZarinPalPaymentProvider.MerchantIdParameter] = ZarinPalSandboxScript.FakeMerchantId,
            [ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter] = ZarinPalSandboxScript.FakeRefundToken,
            [ShaparakZarinPalPaymentProvider.DescriptionParameter] = "Sandbox harness"
        }
    };

    private async Task<InvoiceDto> IssueInvoiceAsync(Guid? tenantId, decimal unitPrice, string description)
    {
        using (As(tenantId))
        {
            var admin = GetRequiredService<IAdminInvoiceAppService>();
            var created = await admin.CreateAsync(new CreateInvoiceDto
            {
                CustomerUserId = UserId,
                CurrencyCode = "IRR",
                Description = description,
                LineItems =
                [
                    new CreateInvoiceLineItemDto
                    {
                        Description = description,
                        Quantity = 1,
                        UnitPrice = unitPrice
                    }
                ]
            });
            return await admin.IssueAsync(created.Id);
        }
    }

    private async Task<PaymentDto> PayInvoiceAsync(
        Guid gatewayId,
        decimal unitPrice,
        string description,
        string idempotencyKey,
        Guid? tenantId = null)
    {
        var invoice = await IssueInvoiceAsync(tenantId, unitPrice, description);
        using (As(tenantId))
        {
            return await GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
            {
                GatewayConfigId = gatewayId,
                IdempotencyKey = idempotencyKey,
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
        }
    }

    private static CreatePaymentDto Payment(Guid gatewayId, decimal amount, string idempotencyKey) => new()
    {
        Amount = amount,
        CurrencyCode = "IRR",
        GatewayConfigId = gatewayId,
        IdempotencyKey = idempotencyKey,
        PayerRedirectUri = "/panel/portal/finance/payment/result"
    };

    private Task<PaymentDto> CallbackAsync(Guid paymentId, string host)
        => CallbackAsync(paymentId, host, "OK", null);

    private async Task<PaymentDto> CallbackAsync(Guid paymentId, string host, string status, string? authority = null)
    {
        PaymentRequest payment;
        using (GetRequiredService<IDataFilter>().Disable<IMultiTenant>())
        {
            payment = await GetRequiredService<IPaymentRequestRepository>().GetAsync(paymentId);
        }

        return await GetRequiredService<IPaymentCallbackAppService>().ProcessAsync(ProviderKey, new PaymentCallbackDto
        {
            CallbackToken = payment.CallbackToken,
            RequestHost = host,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Status"] = status,
                ["Authority"] = authority ?? payment.GatewayReference ?? string.Empty
            }
        });
    }

    private async Task<(InvoiceDto Invoice, PaymentDto Payment)> StartInvoicePaymentAsync(
        Guid gatewayId,
        string idempotencyKey,
        Guid? tenantId = null)
    {
        var invoice = await IssueInvoiceAsync(tenantId, 100_000m, idempotencyKey);
        using (As(tenantId))
        {
            var payment = await GetRequiredService<IInvoiceAppService>().PayWithGatewayAsync(invoice.Id, new PayInvoiceWithGatewayDto
            {
                GatewayConfigId = gatewayId,
                IdempotencyKey = idempotencyKey,
                PayerRedirectUri = "/panel/portal/finance/invoices"
            });
            return (invoice, payment);
        }
    }

    private int VerifyCalls()
        => Script.Calls.Count(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal));

    private async Task<string> CallbackTokenAsync(Guid paymentId, Guid? tenantId)
    {
        using (As(tenantId))
        {
            return (await GetRequiredService<IPaymentRequestRepository>().GetAsync(paymentId)).CallbackToken;
        }
    }

    private IDisposable As(Guid? tenantId)
    {
        var tenant = GetRequiredService<ICurrentTenant>().Change(tenantId);
        var user = GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, UserId.ToString())],
            authenticationType: "Test")));
        return new CallbackScope(tenant, user);
    }

    private sealed class CallbackScope : IDisposable
    {
        private readonly IDisposable _tenant;
        private readonly IDisposable _user;

        public CallbackScope(IDisposable tenant, IDisposable user)
        {
            _tenant = tenant;
            _user = user;
        }

        public void Dispose()
        {
            _user.Dispose();
            _tenant.Dispose();
        }
    }
}
