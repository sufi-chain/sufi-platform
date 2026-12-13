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

public class InvoiceDraftEditorTests : BunitContext
{
    public InvoiceDraftEditorTests()
    {
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, VatLocalizerFactory>();
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public void Invoices_DraftRow_ShowsDeleteAndCancel()
    {
        var razor = File.ReadAllText(Find(
            "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor/Pages/Admin/Invoices.razor"));
        var code = File.ReadAllText(Find(
            "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor/Pages/Admin/Invoices.razor.cs"));

        razor.ShouldContain("Invoicing:DeleteDraft");
        razor.ShouldContain("CanCancel(cell.Item.Status)");
        razor.ShouldContain("DeleteDraftAsync(cell.Item.Id)");
        code.ShouldContain("InvoiceStatus.Draft or InvoiceStatus.Pending or InvoiceStatus.WaitingForPayment");
        code.ShouldContain("Invoicing:ConfirmDeleteDraft");
    }

    [Fact]
    public void InvoiceEditor_FirstSave_NoSecondLoadAndNoErrorBanner()
    {
        var code = File.ReadAllText(Find(
            "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor/Pages/Admin/InvoiceEditor.razor.cs"));

        var skip = code.IndexOf("_skipNextLoadId = _saved.Id", StringComparison.Ordinal);
        var navigate = code.IndexOf("ListRoute}/{_saved.Id}/edit", StringComparison.Ordinal);
        skip.ShouldBeGreaterThan(0);
        navigate.ShouldBeGreaterThan(skip);

        var guard = code.IndexOf("InvoiceId == _skipNextLoadId", StringComparison.Ordinal);
        var load = code.IndexOf("AppService.GetAsync", StringComparison.Ordinal);
        guard.ShouldBeGreaterThanOrEqualTo(0);
        load.ShouldBeGreaterThan(guard);
        code.ShouldContain("skip.Id = null");
        code.ShouldNotContain("HandleErrorAsync");
    }

    [Fact]
    public void InvoiceEditor_DraftVatPercent_Shown()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var draft = new InvoiceDto
        {
            Status = InvoiceStatus.Draft,
            LineItems =
            [
                new InvoiceLineItemDto { TaxRate = 10m, Description = "Plan", Quantity = 1, UnitPrice = 1000m }
            ]
        };

        var cut = Render<VatSummaryProbe>(parameters => parameters.Add(probe => probe.Invoice, draft));

        cut.Markup.ShouldContain("VAT 10%");
        cut.Markup.ShouldContain("Invoicing:VatAppliedAtIssue");

        var editor = File.ReadAllText(Find(
            "modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor/Pages/Admin/InvoiceEditor.razor"));
        editor.ShouldContain("data-testid=\"invoice-vat-preview\"");
        editor.ShouldNotContain("line.TaxRate");
        editor.ShouldNotContain("Invoicing:TaxRate");
    }

    private static string Find(string relativePath)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relativePath);
    }

    private sealed class VatSummaryProbe : SufiFinanceInvoicingComponentBase
    {
        [Parameter] public InvoiceDto Invoice { get; set; } = new();

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, FormatVatSummary(Invoice));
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
