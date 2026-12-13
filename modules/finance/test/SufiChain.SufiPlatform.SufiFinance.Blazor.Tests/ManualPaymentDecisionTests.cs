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
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Volo.Abp.Settings;
using Xunit;
using PaymentsPage = SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin.Payments;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>
/// FIN-40: Manual confirm and reject must ask before they call the service.
/// Payments.Tests is an application suite without bUnit, so these UI tests live here.
/// </summary>
public class ManualPaymentDecisionTests : BunitContext
{
    private readonly IAdminPaymentAppService _payments = Substitute.For<IAdminPaymentAppService>();
    private readonly IUiMessageService _messages = Substitute.For<IUiMessageService>();
    private readonly Guid _paymentId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    public ManualPaymentDecisionTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        ComponentFactories.AddStub<ReadOnlyHooshvareDrawer>();
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<IPageToolbarManager>(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(_payments);
        Services.AddSingleton(_messages);
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        Services.AddSingleton(settings);
        var currencies = Substitute.For<ISufiFinanceCurrencyLookupAppService>();
        currencies.GetActiveListAsync().Returns(new ListResultDto<CurrencyDto>([]));
        Services.AddSingleton(currencies);
        this.AddAuthorization().SetAuthorized("qa-host");
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(SufiFinancePaymentsPermissions.Admin));
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        _payments.GetListAsync(Arg.Any<GetPaymentsInput>())
            .Returns(new PagedResultDto<PaymentDto>(0, []));
        _payments.GetAsync(_paymentId).Returns(new PaymentDto
        {
            Id = _paymentId,
            Amount = 11000m,
            CurrencyCode = "IRR",
            Status = PaymentStatus.PendingManual,
            ManualTransferReference = "QA-REF",
            ProviderKey = "Manual"
        });
    }

    [Fact]
    public async Task DecideManual_Cancel_DoesNotCallService()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(false);
        var cut = Render<PaymentsPage>();
        cut.WaitForState(() => cut.FindAll("button").Count > 0);

        await InvokeDecide(cut, _paymentId, approve: true);

        await _payments.DidNotReceive().DecideManualAsync(Arg.Any<Guid>(), Arg.Any<bool>());
        await _messages.Received(1).ConfirmAsync(
            Arg.Is<string>(text => text.Contains("Payments:ConfirmManualDecision", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public async Task DecideManual_Confirm_CallsServiceOnce()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(true);
        _payments.DecideManualAsync(_paymentId, true).Returns(new PaymentDto { Id = _paymentId, Status = PaymentStatus.Completed });
        var cut = Render<PaymentsPage>();
        cut.WaitForState(() => cut.FindAll("button").Count > 0);

        await InvokeDecide(cut, _paymentId, approve: true);

        await _payments.Received(1).DecideManualAsync(_paymentId, true);
        await _messages.Received(1).ConfirmAsync(
            Arg.Is<string>(text => text.Contains("Payments:ConfirmManualDecision", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    private static async Task InvokeDecide(IRenderedComponent<PaymentsPage> cut, Guid id, bool approve)
    {
        var method = typeof(PaymentsPage).GetMethod("DecideManualAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await cut.InvokeAsync(() => (Task)method.Invoke(cut.Instance, [id, approve])!);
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

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;
        public Guid? Id => null;
        public string? Name => null;
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }
}
