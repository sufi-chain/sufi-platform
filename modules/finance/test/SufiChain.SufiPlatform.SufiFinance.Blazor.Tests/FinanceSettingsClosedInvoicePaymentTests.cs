using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

public class FinanceSettingsClosedInvoicePaymentTests : BunitContext
{
    public FinanceSettingsClosedInvoicePaymentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        var tenant = new HostTenant();
        Services.AddSingleton<ICurrentTenant>(tenant);
        Services.AddSingleton<Volo.Abp.MultiTenancy.ICurrentTenant>(tenant);
        ComponentFactories.AddStub<SbSimpleSelect<string>>(parameters =>
            builder => builder.AddMarkupContent(0, $"<span class=\"closed-invoice-payment\">{parameters.Get(p => p.Value)}</span>"));
    }

    [Fact]
    public void FinanceSettings_ClosedInvoicePayment_ShowsStoredOption_AfterLoad()
    {
        var settings = Substitute.For<IFinanceSettingsAppService>();
        settings.GetAsync().Returns(new FinanceSettingsDto
        {
            OrphanedPaymentDisposition = OrphanedPaymentDispositions.WalletCredit,
            DefaultCurrencyCode = "IRR",
            DisplayCurrencyCode = "IRT"
        });
        Services.AddSingleton(settings);

        var cut = Render<FinanceSettingsGroup>();

        cut.Find(".closed-invoice-payment").TextContent.ShouldBe(OrphanedPaymentDispositions.WalletCredit);
        cut.Markup.ShouldNotContain("Select_Placeholder");
    }

    private sealed class HostTenant : ICurrentTenant, Volo.Abp.MultiTenancy.ICurrentTenant
    {
        public bool IsAvailable => false;
        public Guid? Id => null;
        public string? Name => null;
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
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
