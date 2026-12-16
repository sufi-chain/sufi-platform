using System.Collections.ObjectModel;
using System.ComponentModel;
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
using SufiChain.SufiPlatform.SufiFinance.Permissions;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;
using CurrencyPage = SufiChain.SufiPlatform.SufiFinance.Pages.Currencies.CurrencyList;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

// SHL-07: the currency page rendered "No currencies found." on the first pass, while the grid was still
// showing skeleton rows, because the empty text was not waiting for the list request to finish.
public class CurrencyListLoadingTests : BunitContext
{
    private readonly ISufiFinanceCurrencyAppService _currencies = Substitute.For<ISufiFinanceCurrencyAppService>();

    public CurrencyListLoadingTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        ComponentFactories.AddStub<SufiChain.SufiBlazor.Components.Forms.SbSimpleSelect<CurrencyRoundingMode>>();
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(_currencies);
        this.AddAuthorization().SetAuthorized("qa-host");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(
            SufiFinancePermissions.Currencies.Default,
            SufiFinancePermissions.Currencies.Create,
            SufiFinancePermissions.Currencies.Edit,
            SufiFinancePermissions.Currencies.ChangeStatus,
            SufiFinancePermissions.Currencies.Delete));
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public async Task Empty_text_stays_hidden_while_the_currency_list_is_loading()
    {
        var pending = new TaskCompletionSource<PagedResultDto<CurrencyDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _currencies.GetListAsync(Arg.Any<GetCurrencyListInput>()).Returns(pending.Task);

        var cut = Render<CurrencyPage>();

        cut.WaitForAssertion(
            () => cut.FindAll(".sb-datagrid__row--skeleton").Count.ShouldBeGreaterThan(0),
            timeout: TimeSpan.FromSeconds(10));
        cut.Markup.ShouldNotContain("NoCurrencies");

        pending.SetResult(new PagedResultDto<CurrencyDto>(0, []));

        cut.WaitForAssertion(
            () => cut.Markup.ShouldContain("NoCurrencies"),
            timeout: TimeSpan.FromSeconds(10));
        cut.FindAll(".sb-datagrid__row--skeleton").Count.ShouldBe(0);
    }

    [Fact]
    public void Currency_list_has_a_delete_action()
    {
        var markup = File.ReadAllText(Find("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Blazor/Pages/Currencies/CurrencyList.razor"));
        markup.ShouldContain("SufiFinancePermissions.Currencies.Delete");
        markup.ShouldContain("DeleteAsync");
        File.ReadAllText(Find("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Blazor/Pages/Currencies/CurrencyList.razor.cs"))
            .ShouldContain("Service.DeleteAsync");
    }

    private static string Find(string relative)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relative);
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
