using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiFinance.Payments;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Controllers;

[Route("api/finance/invoices")]
public class InvoiceController : SufiControllerBase, IInvoiceAppService
{
    private readonly IInvoiceAppService _appService;
    public InvoiceController(IInvoiceAppService appService) => _appService = appService;

    [HttpGet] public virtual Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input) => _appService.GetListAsync(input);
    [HttpGet("{id:guid}")] public virtual Task<InvoiceDto> GetAsync(Guid id) => _appService.GetAsync(id);
    [HttpGet("{id:guid}/payment-options")] public virtual Task<InvoicePaymentOptionsDto> GetPaymentOptionsAsync(Guid id) => _appService.GetPaymentOptionsAsync(id);
    [HttpPost("{id:guid}/pay/gateway")] public virtual Task<PaymentDto> PayWithGatewayAsync(Guid id, PayInvoiceWithGatewayDto input) => _appService.PayWithGatewayAsync(id, input);
    [HttpPost("{id:guid}/pay/wallet")] public virtual Task<InvoiceDto> PayWithWalletAsync(Guid id, PayInvoiceWithWalletDto input) => _appService.PayWithWalletAsync(id, input);
}

[Route("api/finance/admin/invoices")]
public class AdminInvoiceController : SufiControllerBase, IAdminInvoiceAppService
{
    private readonly IAdminInvoiceAppService _appService;
    public AdminInvoiceController(IAdminInvoiceAppService appService) => _appService = appService;

    [HttpGet] public virtual Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input) => _appService.GetListAsync(input);
    [HttpGet("{id:guid}")] public virtual Task<InvoiceDto> GetAsync(Guid id) => _appService.GetAsync(id);
    [HttpPost] public virtual Task<InvoiceDto> CreateAsync(CreateInvoiceDto input) => _appService.CreateAsync(input);
    [HttpPut("{id:guid}")] public virtual Task<InvoiceDto> UpdateAsync(Guid id, UpdateInvoiceDto input) => _appService.UpdateAsync(id, input);
    [HttpPost("{id:guid}/issue")] public virtual Task<InvoiceDto> IssueAsync(Guid id) => _appService.IssueAsync(id);
    [HttpPost("{id:guid}/cancel")] public virtual Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto input) => _appService.CancelAsync(id, input);
    [HttpDelete("{id:guid}")] public virtual Task DeleteDraftAsync(Guid id) => _appService.DeleteDraftAsync(id);
}
