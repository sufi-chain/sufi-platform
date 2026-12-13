using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Controllers;

[Route("api/finance/admin/payments")]
public class AdminPaymentController : SufiControllerBase, IAdminPaymentAppService
{
    private readonly IAdminPaymentAppService _appService;

    public AdminPaymentController(IAdminPaymentAppService appService)
    {
        _appService = appService;
    }

    [HttpGet]
    public virtual Task<PagedResultDto<PaymentDto>> GetListAsync(GetPaymentsInput input)
        => _appService.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public virtual Task<PaymentDto> GetAsync(Guid id) => _appService.GetAsync(id);

    [HttpPost("{id:guid}/refund")]
    public virtual Task<PaymentDto> RefundAsync(Guid id, RefundPaymentDto input) => _appService.RefundAsync(id, input);

    [HttpPost("virtual/{trackingNumber:long}/decision")]
    public virtual Task<PaymentDto> DecideVirtualAsync(long trackingNumber, [FromQuery] bool approve)
        => _appService.DecideVirtualAsync(trackingNumber, approve);

    [HttpPost("{id:guid}/manual-decision")]
    public virtual Task<PaymentDto> DecideManualAsync(Guid id, [FromQuery] bool approve)
        => _appService.DecideManualAsync(id, approve);

    [HttpPost("{id:guid}/manual-decision-reason")]
    public virtual Task<PaymentDto> DecideManualAsync(Guid id, [FromBody] DecideManualPaymentDto input)
        => _appService.DecideManualAsync(id, input);
}
