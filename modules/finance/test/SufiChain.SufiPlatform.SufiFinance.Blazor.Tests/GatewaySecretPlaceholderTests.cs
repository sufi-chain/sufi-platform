using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Reflection;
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
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;
using GatewaysPage = SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin.Gateways;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>
/// FIN-02: a stored secret shows a saved placeholder so leaving the field blank is obviously safe.
/// </summary>
public class GatewaySecretPlaceholderTests : BunitContext
{
    private readonly IAdminGatewayConfigAppService _gateways = Substitute.For<IAdminGatewayConfigAppService>();
    private readonly Guid _gatewayId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    public GatewaySecretPlaceholderTests()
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
        this.AddAuthorization().SetAuthorized("qa-host");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(SufiFinancePaymentsPermissions.ManageGateways));
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        _gateways.GetProvidersAsync().Returns(
        [
            new ProviderDescriptorDto
            {
                Key = "Shaparak.ZarinPal",
                DisplayName = "ZarinPal",
                Parameters =
                [
                    new ProviderParameterDescriptorDto
                    {
                        Name = "AuthorizationToken",
                        DisplayName = "Refund authorization token",
                        IsSecret = true,
                        IsRequired = false
                    }
                ]
            }
        ]);
        _gateways.GetCallbackOriginAsync(Arg.Any<string?>()).Returns(new PaymentCallbackOriginDto
        {
            Origin = "https://console.example",
            SampleCallbackUrl = "https://console.example/callback",
            UsesVerifiedDomain = true
        });
        _gateways.GetListAsync(Arg.Any<GetGatewayConfigsInput>())
            .Returns(new PagedResultDto<GatewayConfigDto>(0, []));
        _gateways.GetAsync(_gatewayId).Returns(new GatewayConfigDto
        {
            Id = _gatewayId,
            Name = "Sandbox",
            ProviderKey = "Shaparak.ZarinPal",
            Environment = GatewayEnvironment.Sandbox,
            TimeoutMinutes = 20,
            Parameters = new Dictionary<string, string?>
            {
                ["AuthorizationToken"] = SufiFinancePaymentsConsts.MaskedGatewaySecret
            }
        });
    }

    [Fact]
    public async Task Gateways_StoredSecret_ShowsSavedPlaceholder()
    {
        var cut = Render<GatewaysPage>();
        await InvokeOpenEdit(cut, _gatewayId);

        cut.Markup.ShouldContain("Payments:SecretSaved");
        cut.Markup.ShouldContain("Payments:RemoveSecret");
    }

    [Fact]
    public void Gateways_markup_shows_required_parameter_inline()
    {
        var markup = File.ReadAllText(Find("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Payments.Blazor/Pages/Admin/Gateways.razor"));
        markup.ShouldContain("_parameterErrorName==parameter.Name");
        markup.ShouldContain("_parameterError");
        File.ReadAllText(Find("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Payments.Blazor/Pages/Admin/Gateways.razor.cs"))
            .ShouldContain("GatewayParameterRequired");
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

    private static async Task InvokeOpenEdit(IRenderedComponent<GatewaysPage> cut, Guid id)
    {
        var method = typeof(GatewaysPage).GetMethod("OpenEditAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var stateHasChanged = typeof(ComponentBase).GetMethod("StateHasChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await cut.InvokeAsync(async () =>
        {
            await (Task)method.Invoke(cut.Instance, [id])!;
            stateHasChanged.Invoke(cut.Instance, null);
        });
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
