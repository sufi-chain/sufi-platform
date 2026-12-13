using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Volo.Abp.Settings;
using Xunit;
using GatewaysPage = SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin.Gateways;
using AdminPaymentsPage = SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin.Payments;
using PortalInvoices = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Invoices;
using AdminInvoices = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Admin.Invoices;
using InvoicePrintView = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.InvoicePrintView;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>FIN-30 admin UX: gateway toggle, provider name, amount precision, VAT wording, ledger zone.</summary>
public class FinanceAdminUxTests : BunitContext
{
    private readonly IAdminGatewayConfigAppService _gateways = Substitute.For<IAdminGatewayConfigAppService>();
    private readonly IUiMessageService _messages = Substitute.For<IUiMessageService>();
    private readonly IInvoiceAppService _invoices = Substitute.For<IInvoiceAppService>();
    private readonly IAdminInvoiceAppService _adminInvoices = Substitute.For<IAdminInvoiceAppService>();
    private readonly IAdminPaymentAppService _adminPayments = Substitute.For<IAdminPaymentAppService>();
    private readonly Guid _gatewayId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    public FinanceAdminUxTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<IPageToolbarManager>(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(_gateways);
        Services.AddSingleton(_messages);
        _invoices.GetListAsync(Arg.Any<GetInvoicesInput>()).Returns(new PagedResultDto<InvoiceDto>(0, []));
        Services.AddSingleton(_invoices);
        _adminInvoices.GetListAsync(Arg.Any<GetInvoicesInput>()).Returns(new PagedResultDto<InvoiceDto>(0, []));
        Services.AddSingleton(_adminInvoices);
        _adminPayments.GetListAsync(Arg.Any<GetPaymentsInput>()).Returns(new PagedResultDto<PaymentDto>(0, []));
        Services.AddSingleton(_adminPayments);
        Services.AddSingleton(Substitute.For<IHooshvareCatalogAppService>());
        Services.AddSingleton(Substitute.For<IHooshvareRuntimeAppService>());
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        Services.AddSingleton(settings);
        var currencies = Substitute.For<ISufiFinanceCurrencyLookupAppService>();
        currencies.GetActiveListAsync().Returns(new ListResultDto<CurrencyDto>([]));
        Services.AddSingleton(currencies);
        this.AddAuthorization().SetAuthorized("qa-host");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(
            SufiFinancePaymentsPermissions.ManageGateways,
            SufiFinancePaymentsPermissions.Refund));
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        _gateways.GetProvidersAsync().Returns(
        [
            new ProviderDescriptorDto { Key = "Manual", DisplayName = "Bank transfer" }
        ]);
        _gateways.GetCallbackOriginAsync(Arg.Any<string?>()).Returns(new PaymentCallbackOriginDto());
        _gateways.GetListAsync(Arg.Any<GetGatewayConfigsInput>()).Returns(new PagedResultDto<GatewayConfigDto>(1,
        [
            new GatewayConfigDto
            {
                Id = _gatewayId,
                Name = "Transfer",
                ProviderKey = "Manual",
                IsActive = true,
                Environment = GatewayEnvironment.Production
            }
        ]));
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(false);
    }

    [Fact]
    public void GatewayGrid_ShowsProviderDisplayName()
    {
        var cut = Render<GatewaysPage>();
        cut.Markup.ShouldContain("Bank transfer");
    }

    [Fact]
    public async Task GatewayToggle_ShowsMessage_AndConfirmsDeactivate()
    {
        var cut = Render<GatewaysPage>();
        var button = cut.FindAll("button").First(candidate => candidate.GetAttribute("aria-label") == "Deactivate");
        await button.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        await _gateways.DidNotReceive().SetActiveAsync(Arg.Any<Guid>(), Arg.Any<bool>());

        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(true);
        await button.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        await _gateways.Received(1).SetActiveAsync(_gatewayId, false);
        await _messages.Received().SuccessAsync("Payments:GatewayDeactivated", Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void AdminPaymentsGrid_FormatsAmountWithCurrencyPrecision()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            SufiFinanceAmountFormat.Format(11000.00000000m, "IRR", 0).ShouldBe("11,000 IRR");
            SufiFinanceAmountFormat.Format(11000.00000000m, "IRR", 0).ShouldNotContain(".");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void DraftVatSummary_UsesPreviewWording()
    {
        var root = FindRepoFile("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Domain.Shared/Localization/SufiFinance");
        File.ReadAllText(Path.Combine(root, "en.json")).ShouldContain("Preview at the current rate; the VAT is fixed when the invoice is issued.");
        File.ReadAllText(Path.Combine(root, "fa.json")).ShouldContain("پیش‌نمایش با نرخ فعلی؛ هنگام صدور قطعی می‌شود");
    }

    [Fact]
    public void PortalInvoices_WaitingForManual_ShowsContinue_NotDisabledPay()
    {
        var invoiceId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _invoices.GetListAsync(Arg.Any<GetInvoicesInput>()).Returns(new PagedResultDto<InvoiceDto>(1,
        [
            new InvoiceDto
            {
                Id = invoiceId,
                InvoiceNumber = "INV-4",
                Status = InvoiceStatus.WaitingForPayment,
                CurrencyCode = "IRR",
                PaymentRequestId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                CanContinueManualTransfer = true
            }
        ]));

        var cut = Render<PortalInvoices>();

        cut.FindAll("button").ShouldContain(button => button.GetAttribute("aria-label") == "Payments:ContinueBankTransfer");
        cut.FindAll("button").ShouldNotContain(button => button.GetAttribute("aria-label") == "Invoicing:Pay");
        cut.FindAll("button").First(button => button.GetAttribute("aria-label") == "Payments:ContinueBankTransfer")
            .HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact]
    public async Task PaymentAttempt_InProgress_ShowsWaitingLabel_NotFailed()
    {
        var invoiceId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        _invoices.GetAsync(invoiceId).Returns(new InvoiceDto
        {
            Id = invoiceId,
            InvoiceNumber = "INV-4",
            Status = InvoiceStatus.WaitingForPayment,
            CurrencyCode = "IRR",
            PaymentAttempts =
            [
                new InvoicePaymentAttemptDto
                {
                    Id = Guid.NewGuid(),
                    Method = InvoicePaymentMethod.Gateway,
                    Succeeded = false,
                    FailureReason = null,
                    OccurredAt = new DateTime(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc),
                    ProviderKey = "Manual"
                }
            ]
        });

        var cut = Render<PortalInvoices>();
        var show = typeof(PortalInvoices).GetMethod("ShowDetailsAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await cut.InvokeAsync(() => (Task)show.Invoke(cut.Instance, [invoiceId])!);

        cut.Markup.ShouldContain("InvoiceStatus:WaitingForPayment");
        cut.Markup.ShouldNotContain("Failed");
        InvoiceAttemptLabels.OutcomeKey(false, null).ShouldBe("InvoiceStatus:WaitingForPayment");
        InvoiceAttemptLabels.OutcomeKey(false, ManualTransferSettings.RejectedByAdmin).ShouldBe("Payments:RejectedByAdmin");
        InvoiceAttemptLabels.OutcomeKey(false, ManualTransferSettings.CancelledByPayer).ShouldBe("Payments:CancelledByPayer");
    }

    [Fact]
    public async Task AdminInvoices_Issue_FirstClickOpensConfirm()
    {
        var invoiceId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(false);
        var cut = Render<AdminInvoices>();
        var issue = typeof(AdminInvoices).GetMethod("IssueAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await cut.InvokeAsync(() => (Task)issue.Invoke(cut.Instance, [invoiceId])!);

        await _messages.Received(1).ConfirmAsync("Invoicing:ConfirmIssue", Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>());
        await _adminInvoices.DidNotReceive().IssueAsync(Arg.Any<Guid>());
        await _adminInvoices.DidNotReceive().GetAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task AdminInvoices_Issue_RefreshesRowToPending()
    {
        var invoiceId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var calls = 0;
        _adminInvoices.GetListAsync(Arg.Any<GetInvoicesInput>()).Returns(_ =>
        {
            calls++;
            var status = calls == 1 ? InvoiceStatus.Draft : InvoiceStatus.Pending;
            return new PagedResultDto<InvoiceDto>(1,
            [
                new InvoiceDto { Id = invoiceId, InvoiceNumber = "INV-172", Status = status, CurrencyCode = "IRR" }
            ]);
        });
        _adminInvoices.IssueAsync(invoiceId).Returns(new InvoiceDto
        {
            Id = invoiceId,
            InvoiceNumber = "INV-172",
            Status = InvoiceStatus.Pending,
            CurrencyCode = "IRR"
        });
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(true);

        var cut = Render<AdminInvoices>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("INV-172"));
        var pendingBefore = cut.Markup.Split("InvoiceStatus:Pending").Length - 1;
        var issue = typeof(AdminInvoices).GetMethod("IssueAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await cut.InvokeAsync(() => (Task)issue.Invoke(cut.Instance, [invoiceId])!);

        await _adminInvoices.Received(1).IssueAsync(invoiceId);
        calls.ShouldBeGreaterThan(1);
        var pendingAfter = cut.Markup.Split("InvoiceStatus:Pending").Length - 1;
        pendingAfter.ShouldBeGreaterThan(pendingBefore);
    }

    [Fact]
    public async Task InvoiceDetails_FxLine_ShowsRateAndOriginal()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var invoiceId = Guid.Parse("77777777-7777-7777-7777-777777777777");
            var invoice = FxInvoice(invoiceId, withAttempt: false);
            _invoices.GetAsync(invoiceId).Returns(invoice);
            _adminInvoices.GetAsync(invoiceId).Returns(invoice);

            var portal = Render<PortalInvoices>();
            await OpenDetailsAsync(portal, typeof(PortalInvoices), invoiceId);
            portal.Markup.ShouldContain("Invoicing:FxLine: 1 USD = 42000 IRT");
            portal.Markup.ShouldContain("10.00 USD");

            var admin = Render<AdminInvoices>();
            await OpenDetailsAsync(admin, typeof(AdminInvoices), invoiceId);
            admin.Markup.ShouldContain("Invoicing:FxLine: 1 USD = 42000 IRT");
            admin.Markup.ShouldContain("10.00 USD");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task InvoiceDetails_PaidAttempt_ShowsFrozenRate()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var invoiceId = Guid.Parse("88888888-8888-8888-8888-888888888888");
            _invoices.GetAsync(invoiceId).Returns(FxInvoice(invoiceId, withAttempt: true));

            var portal = Render<PortalInvoices>();
            await OpenDetailsAsync(portal, typeof(PortalInvoices), invoiceId);

            portal.Markup.ShouldContain("Invoicing:FxAtPayment: 42000, 10.00 USD → 420,000 IRT");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void InvoicePrint_FxLine_ShowsRate()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var cut = Render<InvoicePrintView>(parameters => parameters.Add(component => component.Invoice, FxInvoice(Guid.NewGuid(), withAttempt: false)));
            cut.Markup.ShouldContain("Invoicing:FxLine: 1 USD = 42000 IRT");
            cut.Markup.ShouldContain("10.00 USD");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static async Task OpenDetailsAsync<T>(IRenderedComponent<T> cut, Type page, Guid invoiceId)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        var show = page.GetMethod("ShowDetailsAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var refresh = typeof(ComponentBase).GetMethod("StateHasChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await cut.InvokeAsync(async () =>
        {
            await (Task)show.Invoke(cut.Instance, [invoiceId])!;
            refresh.Invoke(cut.Instance, null);
        });
    }

    private static InvoiceDto FxInvoice(Guid invoiceId, bool withAttempt)
    {
        var invoice = new InvoiceDto
        {
            Id = invoiceId,
            InvoiceNumber = "INV-179",
            Status = withAttempt ? InvoiceStatus.Paid : InvoiceStatus.Pending,
            CurrencyCode = "IRT",
            Description = "AI credits",
            LineItems =
            [
                new InvoiceLineItemDto
                {
                    Description = "Credits",
                    Quantity = 1,
                    UnitPrice = 420000,
                    TotalAmount = 420000,
                    OriginalCurrencyCode = "USD",
                    OriginalUnitPrice = 10,
                    FxRate = 42000
                }
            ]
        };
        if (withAttempt)
        {
            invoice.PaymentAttempts.Add(new InvoicePaymentAttemptDto
            {
                Id = Guid.NewGuid(),
                Method = InvoicePaymentMethod.Gateway,
                Succeeded = true,
                OccurredAt = new DateTime(2026, 11, 27, 11, 8, 0, DateTimeKind.Utc),
                ProviderKey = "ZarinPal",
                FxRate = 42000,
                OriginalCurrencyCode = "USD",
                OriginalAmount = 10,
                SettledAmount = 420000
            });
        }

        return invoice;
    }

    [Fact]
    public async Task AdminPayments_RefundDisabled_ShowsReasonTooltip()
    {
        var paymentId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        _adminPayments.GetListAsync(Arg.Any<GetPaymentsInput>()).Returns(new PagedResultDto<PaymentDto>(1,
        [
            new PaymentDto
            {
                Id = paymentId,
                TrackingNumber = 7,
                Amount = 100,
                CurrencyCode = "IRR",
                ProviderKey = "Manual",
                Status = PaymentStatus.Completed,
                CanRefund = false,
                RefundUnavailableReason = "Payments:RefundUnavailableProvider"
            }
        ]));

        var cut = Render<AdminPaymentsPage>();
        cut.WaitForAssertion(() => cut.FindAll("button").ShouldContain(button => button.GetAttribute("aria-label") == "Payments:Refund"));
        var refund = cut.FindAll("button").First(button => button.GetAttribute("aria-label") == "Payments:Refund");
        refund.HasAttribute("disabled").ShouldBeTrue();
        var wrapper = refund.Closest("span.sb-tooltip-wrapper")!;
        await wrapper.MouseEnterAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Payments:RefundUnavailableProvider"), timeout: TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task PortalPay_TransferSubmitted_ClosesDialogAndRefreshes()
    {
        var invoiceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        _invoices.GetAsync(invoiceId).Returns(new InvoiceDto { Id = invoiceId, Status = InvoiceStatus.Pending, CurrencyCode = "IRR" });
        _invoices.GetPaymentOptionsAsync(invoiceId).Returns(new InvoicePaymentOptionsDto
        {
            InvoiceId = invoiceId,
            Amount = 10,
            CurrencyCode = "IRR",
            Gateways = [new GatewayConfigDto { Id = _gatewayId, Name = "Transfer", ProviderKey = "Manual" }]
        });
        var paymentId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        _invoices.PayWithGatewayAsync(invoiceId, Arg.Any<PayInvoiceWithGatewayDto>()).Returns(new PaymentDto
        {
            Id = paymentId,
            Transport = new PaymentTransportDto { Type = ManualPaymentProviderConsts.TransportType, HiddenFields = new Dictionary<string, string>() }
        });
        var razor = File.ReadAllText(Path.Combine(
            FindRepoFile("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor/Pages"),
            "Invoices.razor"));
        razor.ShouldContain("TransferSubmitted=\"@OnTransferSubmittedAsync\"");

        var cut = Render<PortalInvoices>();
        var openPay = typeof(PortalInvoices).GetMethod("OpenPayAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var pay = typeof(PortalInvoices).GetMethod("PayWithGatewayAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var submitted = typeof(PortalInvoices).GetMethod("OnTransferSubmittedAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await cut.InvokeAsync(async () =>
        {
            await (Task)openPay.Invoke(cut.Instance, [invoiceId])!;
            await (Task)pay.Invoke(cut.Instance, null)!;
            await (Task)submitted.Invoke(cut.Instance, [new PaymentDto { Id = paymentId }])!;
        });

        var payOpen = typeof(PortalInvoices).GetField("_payOpen", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        payOpen.GetValue(cut.Instance).ShouldBe(false);
        await _invoices.Received().GetListAsync(Arg.Any<GetInvoicesInput>());
    }

    [Fact]
    public void WalletLedger_ShowsUserTimeZone()
    {
        var zone = UserTimeZoneDisplay.Resolve("Asia/Tehran");
        var text = SufiFinanceUserTime.Format(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), zone);
        text.ShouldContain("2026-12-01 03:30");
        text.ShouldContain("Asia/Tehran");
    }

    private static string FindRepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(relative);
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();
        public ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();
        public object? ToolbarContent { get; set; }
        public void Reset() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;
        public GrantingAuthorizationService(params string[] granted) => _granted = new HashSet<string>(granted, StringComparer.Ordinal);
        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());
        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Success());
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => KeyLocalizer.Instance;
        public IStringLocalizer Create(string baseName, string location) => KeyLocalizer.Instance;
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public static readonly KeyLocalizer Instance = new();
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
