using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Mcp;

[Authorize]
public class InvoiceOpsMcpAppService : SufiApplicationService
{
    private const int MaxResults = 50;

    protected IAdminInvoiceAppService Invoices { get; }

    public InvoiceOpsMcpAppService(IAdminInvoiceAppService invoices)
    {
        Invoices = invoices;
    }

    [SufiAiMcpTool(InvoiceOpsHooshvareKeys.Tools.ListInvoices,
        "Lists invoices. Does not issue, cancel, or pay them.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinanceInvoicingPermissions.Admin)]
    public virtual async Task<object> ListInvoicesAsync(string? filter = null, string? status = null)
    {
        var page = await Invoices.GetListAsync(new GetInvoicesInput
        {
            Filter = filter,
            Status = Enum.TryParse<InvoiceStatus>(status, true, out var parsed) ? parsed : null,
            MaxResultCount = MaxResults
        });
        return new
        {
            page.TotalCount,
            Items = page.Items.Select(invoice => MapInvoice(invoice, includeLines: false)).ToList()
        };
    }

    [SufiAiMcpTool(InvoiceOpsHooshvareKeys.Tools.GetInvoice,
        "Returns one invoice with lines. Does not issue, cancel, or pay it.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinanceInvoicingPermissions.Admin)]
    public virtual async Task<object> GetInvoiceAsync(Guid id) => MapInvoice(await Invoices.GetAsync(id), includeLines: true);

    private static object MapInvoice(InvoiceDto invoice, bool includeLines) => new
    {
        invoice.Id,
        invoice.InvoiceNumber,
        invoice.CustomerUserId,
        invoice.CurrencyCode,
        invoice.Description,
        Status = invoice.Status.ToString(),
        invoice.Subtotal,
        invoice.TaxAmount,
        invoice.TotalAmount,
        invoice.DueDate,
        invoice.PaidAt,
        LineItems = includeLines
            ? invoice.LineItems.Select(line => new
            {
                line.Description,
                line.Quantity,
                line.UnitPrice,
                line.TaxRate,
                line.TotalAmount
            }).ToList()
            : null,
        PaymentAttempts = includeLines
            ? invoice.PaymentAttempts.Select(attempt => new
            {
                Method = attempt.Method.ToString(),
                attempt.Succeeded,
                attempt.ProviderKey,
                attempt.FailureReason,
                attempt.OccurredAt
            }).ToList()
            : null
    };
}
