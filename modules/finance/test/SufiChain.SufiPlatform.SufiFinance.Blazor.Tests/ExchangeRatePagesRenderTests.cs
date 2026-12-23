using System.Collections.ObjectModel;
using System.Globalization;
using System.ComponentModel;
using System.IO;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;
using AdminPage = SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Pages.Admin.ExchangeRates;
using PortalPage = SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Pages.ExchangeRates;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

// sufi-chain#483: a Demo-tenant user with exchange-rate permissions but no SufiFinance.Currencies permission got a
// blank /panel/finance/exchange-rates page, because the closed manual-rate dialog still rendered the currency
// pickers and their lookup threw AbpAuthorizationException.
public class ExchangeRatePagesRenderTests : BunitContext
{
    private readonly ISufiFinanceCurrencyLookupAppService _lookup = Substitute.For<ISufiFinanceCurrencyLookupAppService>();
    private readonly IAdminExchangeRateAppService _adminRates = Substitute.For<IAdminExchangeRateAppService>();
    private readonly IProviderConfigurationAppService _providers = Substitute.For<IProviderConfigurationAppService>();
    private readonly IExchangeRateAppService _rates = Substitute.For<IExchangeRateAppService>();
    private readonly PageLayoutStub _layout = new();

    public ExchangeRatePagesRenderTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        // The closed provider dialog is not what this test covers. Its enum SbSimpleSelect re-renders forever under bUnit's
        // synchronous renderer (a standalone SbSimpleSelect<enum> overflows the stack too), so it is stubbed.
        ComponentFactories.AddStub<SufiChain.SufiBlazor.Components.Forms.SbSimpleSelect<ExchangeProviderKind>>();
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new DemoTenant());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(_layout);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);

        _adminRates.GetListAsync(Arg.Any<GetExchangeRatesInput>())
            .Returns(new PagedResultDto<ExchangeRateDto>(1, [new ExchangeRateDto { FromCurrency = "USD", ToCurrency = "EUR", Rate = 0.9m }]));
        _rates.GetListAsync(Arg.Any<GetExchangeRatesInput>())
            .Returns(new PagedResultDto<ExchangeRateDto>(1, [new ExchangeRateDto { FromCurrency = "USD", ToCurrency = "EUR", Rate = 0.9m }]));
        _providers.GetListAsync(Arg.Any<GetProviderConfigurationsInput>())
            .Returns(new PagedResultDto<ProviderConfigurationDto>(0, []));
        Services.AddSingleton(_lookup);
        Services.AddSingleton(_adminRates);
        Services.AddSingleton(_providers);
        Services.AddSingleton(_rates);
        var time = Substitute.For<IUserTimeZoneDisplay>();
        time.GetAsync().Returns(UserTimeZoneDisplay.Resolve("Asia/Tehran"));
        Services.AddSingleton(time);
    }

    [Fact]
    public async Task View_only_user_without_currency_permission_renders_the_admin_page()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        DenyCurrencyLookup();

        var cut = Render<AdminPage>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:Rates"));
        cut.WaitForAssertion(() => _adminRates.Received().GetListAsync(Arg.Any<GetExchangeRatesInput>()));
        await _lookup.DidNotReceive().GetActiveListAsync();
        cut.Markup.ShouldNotContain("currency-lookup");
        RenderToolbar().Markup.ShouldNotContain("ExchangeRates:AddManualRate");
        RenderToolbar().Markup.ShouldNotContain("ExchangeRates:AddProvider");
        RenderToolbar().Markup.ShouldNotContain("ExchangeRates:RefreshAll");
    }

    // sufi-chain#408 (QA 408-1): the rates grid shows the last-updated (ObservedAt) column, so the host admin can
    // see when the manual USD rate was last set.
    [Fact]
    public void Admin_rates_grid_shows_the_last_updated_column()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        DenyCurrencyLookup();

        var cut = Render<AdminPage>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:Rates"));
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:LastUpdated"));
        cut.Markup.ShouldContain("ExchangeRates:ExpiresAt");
    }

    [Fact]
    public void RatesGrid_ManualRow_ShowsDelete()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default, SufiFinanceExchangeRatesPermissions.ManageRates);
        DenyCurrencyLookup();
        var manualId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var providerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        _adminRates.GetListAsync(Arg.Any<GetExchangeRatesInput>()).Returns(new PagedResultDto<ExchangeRateDto>(2,
        [
            new ExchangeRateDto { Id = manualId, FromCurrency = "EUR", ToCurrency = "TRY", Rate = 30m, IsManual = true, ProviderKey = "manual" },
            new ExchangeRateDto { Id = providerId, FromCurrency = "USD", ToCurrency = "EUR", Rate = 0.9m, IsManual = false, ProviderKey = "ecb" }
        ]));

        var cut = Render<AdminPage>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:DeleteManual"));
        cut.FindAll("button[aria-label='ExchangeRates:DeleteManual']").Count.ShouldBe(1);
    }

    [Fact]
    public void View_only_user_without_currency_permission_renders_the_portal_page_with_a_message()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        DenyCurrencyLookup();

        var cut = Render<PortalPage>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Currencies:LookupNotAllowed"));
        cut.WaitForAssertion(() => _rates.Received().GetListAsync(Arg.Any<GetExchangeRatesInput>()));
        cut.Markup.ShouldContain("ExchangeRates:QuotePreview");
    }

    [Fact]
    public async Task A_failed_quote_replaces_the_previous_result_with_the_pair_error()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        AllowCurrencyLookup();
        _rates.CreateQuoteAsync(Arg.Any<CreateConversionQuoteDto>())
            .ThrowsAsync(new BusinessException(SufiFinanceExchangeRatesErrorCodes.RateStale)
                .WithData("FromCurrency", "USD")
                .WithData("ToCurrency", "IRR"));

        var cut = Render<QuotePortalPage>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:QuotePreview"));
        await cut.InvokeAsync(() =>
        {
            cut.Instance.SetPair("USD", "IRR");
            cut.Instance.ShowPreviousQuote();
        });
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("12345.67"));

        await cut.InvokeAsync(() => cut.Instance.QuoteAsync());

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("The USD/IRR exchange rate has expired."));
        cut.Markup.ShouldNotContain("12345.67");
    }

    [Fact]
    public async Task Changing_a_quote_input_clears_the_previous_result()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        AllowCurrencyLookup();

        var cut = Render<QuotePortalPage>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:QuotePreview"));
        await cut.InvokeAsync(() => cut.Instance.ShowPreviousQuote());
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("12345.67"));

        await cut.InvokeAsync(async () => await cut.Instance.ChangeFromAsync("USD"));

        cut.WaitForAssertion(() => cut.Markup.ShouldNotContain("12345.67"));
        File.ReadAllText(FindRepoFile(
                "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor/Pages/ExchangeRates.razor"))
            .ShouldContain("@bind-Value:after=\"ClearQuote\"");
    }

    [Fact]
    public async Task QuotePreview_ObservedAt_InUserZone()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        AllowCurrencyLookup();
        var observed = new DateTime(2026, 11, 28, 4, 16, 50, DateTimeKind.Utc);
        var expires = new DateTime(2126, 11, 28, 4, 16, 50, DateTimeKind.Utc);
        _rates.CreateQuoteAsync(Arg.Any<CreateConversionQuoteDto>()).Returns(new ConversionQuoteDto
        {
            SourceAmount = 1,
            FromCurrency = "IRT",
            ToCurrency = "IRR",
            ResultAmount = 10m,
            Rate = 10m,
            ProviderKey = "system",
            Precision = 2,
            ObservedAt = observed,
            ExpiresAt = expires,
            Path = ["IRT", "IRR"]
        });

        var cut = Render<QuotePortalPage>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:QuotePreview"));
        await cut.InvokeAsync(() =>
        {
            cut.Instance.SetPair("IRT", "IRR");
            return cut.Instance.QuoteAsync();
        });

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("2026-11-28 07:46:50"));
        cut.Markup.ShouldContain("2126-11-28 07:46:50");
        cut.Markup.ShouldNotContain("2026-11-28 04:16:50");
    }

    [Fact]
    public void RatesGrid_ObservedAt_InUserZone()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        AllowCurrencyLookup();
        _rates.GetListAsync(Arg.Any<GetExchangeRatesInput>()).Returns(new PagedResultDto<ExchangeRateDto>(1,
        [
            new ExchangeRateDto
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                FromCurrency = "IRT",
                ToCurrency = "IRR",
                Rate = 10m,
                ProviderKey = "system",
                ObservedAt = new DateTime(2026, 11, 28, 4, 16, 50, DateTimeKind.Utc),
                ExpiresAt = new DateTime(2126, 11, 28, 4, 16, 50, DateTimeKind.Utc),
                IsFresh = true
            }
        ]));

        var cut = Render<PortalPage>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("2026-11-28 07:46:50"));
        cut.Markup.ShouldContain("2126-11-28 07:46:50");
        cut.Markup.ShouldNotContain("2026-11-28 04:16:50");
    }

    private static string FindRepoFile(string relativePath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate)) return candidate;
        }

        throw new FileNotFoundException(relativePath);
    }

    [Fact]
    public void Portal_currency_picker_lists_currencies_when_the_lookup_is_allowed()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default);
        AllowCurrencyLookup();

        var cut = Render<PortalPage>();

        cut.WaitForAssertion(() => CurrencyOptions(cut).ShouldContain("USD"));
        CurrencyOptions(cut).ShouldContain("EUR");
        CurrencyOptions(cut).ShouldNotContain("IRR");
        cut.Markup.ShouldNotContain("Currencies:LookupNotAllowed");
    }

    [Fact]
    public async Task Manage_user_opens_the_manual_rate_dialog_and_sees_the_currencies()
    {
        GrantOnly(
            SufiFinanceExchangeRatesPermissions.Default,
            SufiFinanceExchangeRatesPermissions.ManageRates,
            SufiFinanceExchangeRatesPermissions.ManageProviders);
        AllowCurrencyLookup();

        var cut = Render<OpenableAdminPage>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:Rates"));
        RenderToolbar().Markup.ShouldContain("ExchangeRates:AddManualRate");
        await _lookup.DidNotReceive().GetActiveListAsync();

        await cut.InvokeAsync(cut.Instance.OpenManual);

        cut.WaitForAssertion(() => CurrencyOptions(cut).ShouldContain("USD"));
        CurrencyOptions(cut).ShouldContain("EUR");
        CurrencyOptions(cut).ShouldNotContain("IRR");
        cut.Markup.ShouldNotContain("Currencies:LookupNotAllowed");
        await _lookup.Received().GetActiveListAsync();
    }

    [Fact]
    public async Task Manage_user_without_currency_lookup_gets_a_message_in_the_dialog_not_a_blank_page()
    {
        GrantOnly(SufiFinanceExchangeRatesPermissions.Default, SufiFinanceExchangeRatesPermissions.ManageRates);
        DenyCurrencyLookup();

        var cut = Render<OpenableAdminPage>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("ExchangeRates:Rates"));

        await cut.InvokeAsync(cut.Instance.OpenManual);

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Currencies:LookupNotAllowed"));
        cut.Markup.ShouldContain("ExchangeRates:Rates");
    }

    private static List<string?> CurrencyOptions(IRenderedComponent<Microsoft.AspNetCore.Components.IComponent> cut) =>
        cut.FindComponents<SufiChain.SufiBlazor.Components.Forms.SbSelectOption<string>>().Select(option => option.Instance.Value).ToList();

    private IRenderedComponent<ContainerFragment> RenderToolbar()
    {
        var fragment = _layout.ToolbarContent as RenderFragment;
        fragment.ShouldNotBeNull();
        return Render<ContainerFragment>(parameters => parameters.AddChildContent(fragment));
    }

    private void GrantOnly(params string[] permissions)
    {
        this.AddAuthorization().SetAuthorized("qa-nonadmin");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(permissions));
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private void DenyCurrencyLookup() =>
        _lookup.GetActiveListAsync().ThrowsAsync(new AbpAuthorizationException(code: AbpAuthorizationErrorCodes.GivenPolicyHasNotGranted));

    private void AllowCurrencyLookup() =>
        _lookup.GetActiveListAsync().Returns(new ListResultDto<CurrencyDto>(
        [
            new CurrencyDto { Code = "EUR", Name = "Euro", IsActive = true },
            new CurrencyDto { Code = "USD", Name = "US Dollar", IsActive = true },
            new CurrencyDto { Code = "IRR", Name = "Rial", IsActive = false },
        ]));

    public sealed class QuotePortalPage : PortalPage
    {
        public void SetPair(string from, string to)
        {
            _quoteInput.FromCurrency = from;
            _quoteInput.ToCurrency = to;
            _quoteInput.Amount = 1;
        }

        public void ShowPreviousQuote()
        {
            _quote = new ConversionQuoteDto
            {
                SourceAmount = 1,
                FromCurrency = "EUR",
                ToCurrency = "USD",
                ResultAmount = 12345.67m,
                Rate = 12345.67m,
                ProviderKey = "old",
                Path = ["EUR", "USD"]
            };
            _quoteError = null;
            StateHasChanged();
        }

        public async Task ChangeFromAsync(string value)
        {
            await OnQuoteFromChangedAsync(value);
            StateHasChanged();
        }

        public Task QuoteAsync() => CreateQuoteAsync();
    }

    public sealed class OpenableAdminPage : AdminPage
    {
        // Same effect as the toolbar button: open the dialog, then re-render as an event handler would.
        public async Task OpenManual()
        {
            await OpenManualAsync();
            StateHasChanged();
        }
    }

    public sealed class ContainerFragment : ComponentBase
    {
        [Parameter] public RenderFragment? ChildContent { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) =>
            builder.AddContent(0, ChildContent);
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
        // AuthorizeView resolves the policy first and calls this overload; bUnit's policy requirement carries the name.
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(requirements.All(requirement => requirement.GetType().GetProperties()
                .Where(property => property.PropertyType == typeof(string))
                .Any(property => property.GetValue(requirement) is string name && _granted.Contains(name)))
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());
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
        public LocalizedString this[string name] => new(name, Text(name), resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, Text(name), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];

        private static string Text(string name) => name switch
        {
            SufiFinanceExchangeRatesErrorCodes.RateStale => "The {FromCurrency}/{ToCurrency} exchange rate has expired.",
            SufiFinanceExchangeRatesErrorCodes.RateNotFound => "No exchange rate is set for {FromCurrency}/{ToCurrency}.",
            _ => name
        };
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class DemoTenant : ICurrentTenant
    {
        public bool IsAvailable => true;
        public Guid? Id { get; } = Guid.NewGuid();
        public string? Name => "Demo";
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }
}