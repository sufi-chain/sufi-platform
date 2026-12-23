using System.ComponentModel;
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
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiFinance.Components;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using SufiChain.SufiPlatform.Users.Blazor.Public.Components;
using Volo.Abp.Authorization;
using Volo.Abp.Settings;
using Xunit;
using AdminList = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Admin.Invoices;
using AdminPrint = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Admin.InvoicePrint;
using PortalList = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Invoices;
using PortalPrint = SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.InvoicePrint;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

public class InvoicePrintPageTests : BunitContext
{
    private static readonly Guid InvoiceId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private readonly IInvoiceAppService _portal = Substitute.For<IInvoiceAppService>();
    private readonly IAdminInvoiceAppService _admin = Substitute.For<IAdminInvoiceAppService>();
    private readonly ISettingProvider _settings = Substitute.For<ISettingProvider>();
    private readonly MutableTenant _tenant = new();

    public InvoicePrintPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        ComponentFactories.AddStub<SufiFinanceCurrencySelect>();
        ComponentFactories.AddStub<SufiUserSelect>();
        ComponentFactories.AddStub<ReadOnlyHooshvareDrawer>();
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        Services.AddSingleton(_settings);
        Services.AddSingleton(_portal);
        Services.AddSingleton(_admin);
        Services.AddSingleton<ICurrentTenant>(_tenant);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        this.AddAuthorization().SetAuthorized("invoice-print");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService());
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        _portal.GetListAsync(Arg.Any<GetInvoicesInput>())
            .Returns(new PagedResultDto<InvoiceDto>(1, [Sample()]));
        _admin.GetListAsync(Arg.Any<GetInvoicesInput>())
            .Returns(new PagedResultDto<InvoiceDto>(1, [Sample()]));
        _portal.GetAsync(InvoiceId).Returns(Sample());
        _admin.GetAsync(InvoiceId).Returns(Sample());
    }

    [Fact]
    public void Portal_print_shows_stored_vat_when_the_current_setting_is_different()
    {
        UseHost();
        UseSettings(printEnabled: true);
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var cut = Render<PortalPrint>(parameters => parameters.Add(page => page.InvoiceId, InvoiceId));

            cut.WaitForAssertion(() => cut.Markup.ShouldContain("data-invoice-vat-percent=\"10\""));
            cut.Markup.ShouldContain("data-invoice-vat-enabled=\"true\"");
            cut.Markup.ShouldContain("data-invoice-tax=\"100000.00\"");
            cut.Markup.ShouldContain("100,000.00");
            cut.Markup.ShouldContain("INV-PRINT-1");
            cut.Markup.ShouldContain("Sufi");
            cut.Markup.ShouldContain("dir=\"ltr\"");
            cut.Markup.ShouldContain("2024-03-20");
            cut.Markup.ShouldNotContain("data-invoice-vat-percent=\"9\"");
            cut.Markup.ShouldNotContain("90,000.00");
            cut.Find(".invoice-print-actions");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public void Admin_print_is_rtl_in_fa_and_keeps_the_stored_vat()
    {
        UseTenant("Demo");
        UseSettings(printEnabled: true);
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fa-IR");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fa-IR");
        try
        {
            var cut = Render<AdminPrint>(parameters => parameters.Add(page => page.InvoiceId, InvoiceId));

            cut.WaitForAssertion(() => cut.Markup.ShouldContain("data-invoice-vat-percent=\"10\""));
            cut.Markup.ShouldContain("data-invoice-tax=\"100000.00\"");
            cut.Markup.ShouldContain("dir=\"rtl\"");
            cut.Markup.ShouldContain("lang=\"fa\"");
            cut.Markup.ShouldContain("Demo");
            cut.Markup.ShouldNotContain("2024");
            cut.Markup.ShouldNotContain("data-invoice-vat-percent=\"9\"");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public async Task Print_page_hides_the_invoice_when_the_flag_is_off()
    {
        UseHost();
        UseSettings(printEnabled: false);

        var portal = Render<PortalPrint>(parameters => parameters.Add(page => page.InvoiceId, InvoiceId));
        var admin = Render<AdminPrint>(parameters => parameters.Add(page => page.InvoiceId, InvoiceId));

        portal.WaitForAssertion(() => portal.Markup.ShouldContain("Invoicing:PrintDisabled"));
        admin.WaitForAssertion(() => admin.Markup.ShouldContain("Invoicing:PrintDisabled"));
        portal.Markup.ShouldNotContain("INV-PRINT-1");
        admin.Markup.ShouldNotContain("INV-PRINT-1");
        portal.Markup.ShouldNotContain("invoice-print-actions");
        await _portal.DidNotReceive().GetAsync(Arg.Any<Guid>());
        await _admin.DidNotReceive().GetAsync(Arg.Any<Guid>());
    }

    [Fact]
    public void Lists_show_a_print_action_only_when_the_flag_is_on()
    {
        UseHost();
        UseSettings(printEnabled: true);

        var portal = Render<PortalList>();
        var admin = Render<AdminList>();

        portal.WaitForAssertion(() => portal.Markup.ShouldContain("data-print-href=\"/panel/portal/finance/invoices/" + InvoiceId + "/print\""));
        admin.WaitForAssertion(() => admin.Markup.ShouldContain("data-print-href=\"/panel/finance/invoices/" + InvoiceId + "/print\""));
        portal.Markup.ShouldContain("Invoicing:Print");
        admin.Markup.ShouldContain("Invoicing:Print");
    }

    [Fact]
    public void Lists_have_no_print_entry_when_the_flag_is_off()
    {
        UseHost();
        UseSettings(printEnabled: false);

        var portal = Render<PortalList>();
        var admin = Render<AdminList>();

        portal.WaitForAssertion(() => portal.Markup.ShouldContain("INV-PRINT-1"));
        admin.WaitForAssertion(() => admin.Markup.ShouldContain("INV-PRINT-1"));
        portal.Markup.ShouldNotContain("Invoicing:Print");
        admin.Markup.ShouldNotContain("Invoicing:Print");
        portal.Markup.ShouldNotContain("/print");
        admin.Markup.ShouldNotContain("/print");
    }

    private void UseSettings(bool printEnabled)
    {
        _settings.GetOrNullAsync(Arg.Any<string>()).Returns(call =>
        {
            var name = call.ArgAt<string>(0);
            if (name == SufiFinanceSettings.InvoicePrintEnabled)
            {
                return printEnabled ? "true" : "false";
            }

            if (name == SufiFinanceSettings.VatPercent)
            {
                return "9";
            }

            if (name == SufiFinanceSettings.VatEnabled)
            {
                return "false";
            }

            return null;
        });
    }

    private void UseHost()
    {
        _tenant.Name = null;
        _tenant.Id = null;
        _tenant.IsAvailable = false;
    }

    private void UseTenant(string name)
    {
        _tenant.Name = name;
        _tenant.Id = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");
        _tenant.IsAvailable = true;
    }

    private static InvoiceDto Sample() => new()
    {
        Id = InvoiceId,
        InvoiceNumber = "INV-PRINT-1",
        CustomerUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1"),
        CurrencyCode = "IRR",
        Description = "Starter yearly",
        Status = InvoiceStatus.Pending,
        DueDate = new DateTime(2024, 3, 20, 0, 0, 0, DateTimeKind.Utc),
        Subtotal = 1_000_000m,
        TaxAmount = 100_000m,
        TotalAmount = 1_100_000m,
        VatEnabledAtIssue = true,
        VatPercentAtIssue = 10m,
        LineItems =
        [
            new InvoiceLineItemDto
            {
                Description = "Starter yearly",
                Quantity = 1,
                UnitPrice = 1_000_000m,
                TaxAmount = 100_000m,
                TotalAmount = 1_100_000m
            }
        ]
    };

    private sealed class MutableTenant : ICurrentTenant
    {
        public bool IsAvailable { get; set; }
        public Guid? Id { get; set; }
        public string? Name { get; set; }
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public System.Collections.ObjectModel.ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();
        public System.Collections.ObjectModel.ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();
        public object? ToolbarContent { get; set; }
        public void Reset() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity("Test"));
        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(AuthorizationResult.Success());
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
