using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Blazor.Tests;

/// <summary>
/// FIN-31: an issued invoice's VAT percent must use Persian digits under fa.
/// There is no Issued status; the non-draft branch is the issued summary.
/// </summary>
public class InvoiceVatSummaryDigitTests : BunitContext
{
    public InvoiceVatSummaryDigitTests()
    {
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, VatLocalizerFactory>();
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public void FormatVatSummary_Issued_Fa_UsesPersianDigits()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fa");
        try
        {
            var cut = Render<VatSummaryProbe>(parameters => parameters.Add(probe => probe.Invoice, Issued(10m)));
            cut.Markup.ShouldContain("\u06F1\u06F0");
            cut.Markup.ShouldNotContain("VAT 10%");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void FormatVatSummary_Issued_En_KeepsLatinDigits()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en");
        try
        {
            var cut = Render<VatSummaryProbe>(parameters => parameters.Add(probe => probe.Invoice, Issued(10m)));
            cut.Markup.ShouldContain("VAT 10%");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static InvoiceDto Issued(decimal percent) => new()
    {
        Status = InvoiceStatus.Pending,
        VatEnabledAtIssue = true,
        VatPercentAtIssue = percent
    };

    private sealed class VatSummaryProbe : SufiFinanceInvoicingComponentBase
    {
        [Parameter] public InvoiceDto Invoice { get; set; } = new();

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.AddContent(0, FormatVatSummary(Invoice));
        }
    }

    private sealed class VatLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => VatLocalizer.Instance;
        public IStringLocalizer Create(string baseName, string location) => VatLocalizer.Instance;
    }

    private sealed class VatLocalizer : IStringLocalizer
    {
        public static readonly VatLocalizer Instance = new();
        public LocalizedString this[string name] => new(name, name == "Invoicing:VatPercent" ? "VAT {0}%" : name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => this[name];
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
