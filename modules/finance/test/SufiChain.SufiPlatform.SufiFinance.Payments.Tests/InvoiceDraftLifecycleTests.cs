using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class InvoiceDraftLifecycleTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Draft_Delete_Allowed()
    {
        var invoice = Draft();

        invoice.DeleteDraft();

        invoice.Status.ShouldBe(InvoiceStatus.Draft);
    }

    [Fact]
    public void Draft_Cancel_Allowed_WithReason()
    {
        var invoice = Draft();

        invoice.Cancel("mistaken draft", DateTime.UtcNow, Guid.NewGuid());

        invoice.Status.ShouldBe(InvoiceStatus.Cancelled);
        invoice.TerminalReason.ShouldBe("mistaken draft");
    }

    [Fact]
    public void Pending_Delete_Refused()
    {
        var invoice = Draft();
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 10m);

        var exception = Should.Throw<BusinessException>(() => invoice.DeleteDraft());

        exception.Code.ShouldBe(SufiFinanceInvoicingErrorCodes.InvoiceNotEditable);
        invoice.Status.ShouldBe(InvoiceStatus.Pending);
    }

    private static Invoice Draft()
    {
        var id = Guid.NewGuid();
        var invoice = new Invoice(id, null, "INV-TEST", CustomerId, "IRR", "Plan", null, null, null);
        invoice.ReplaceLines(
        [
            new InvoiceLineItem(Guid.NewGuid(), id, "Plan", 1, 1000m, 0m, null, null, 0)
        ], vatEnabled: true, vatPercent: 10m);
        return invoice;
    }
}
