using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public interface IInvoiceAppService : IApplicationService
{
    Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input);
    Task<InvoiceDto> GetAsync(Guid id);
    Task<InvoicePaymentOptionsDto> GetPaymentOptionsAsync(Guid id);
    Task<PaymentDto> PayWithGatewayAsync(Guid id, PayInvoiceWithGatewayDto input);
    Task<InvoiceDto> PayWithWalletAsync(Guid id, PayInvoiceWithWalletDto input);
}

public interface IAdminInvoiceAppService : IApplicationService
{
    Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input);
    Task<InvoiceDto> GetAsync(Guid id);
    Task<InvoiceDto> CreateAsync(CreateInvoiceDto input);
    Task<InvoiceDto> UpdateAsync(Guid id, UpdateInvoiceDto input);
    Task<InvoiceDto> IssueAsync(Guid id);
    Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto input);
    Task DeleteDraftAsync(Guid id);
}
