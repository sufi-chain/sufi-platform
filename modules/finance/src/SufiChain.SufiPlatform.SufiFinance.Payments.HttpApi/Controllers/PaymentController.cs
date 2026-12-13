using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Controllers;

[Route("api/finance/payments")]
public class PaymentController : SufiControllerBase, IPaymentAppService
{
    private readonly IPaymentAppService _appService;

    public PaymentController(IPaymentAppService appService)
    {
        _appService = appService;
    }

    [HttpPost]
    public virtual Task<PaymentDto> CreateAsync(CreatePaymentDto input) => _appService.CreateAsync(input);

    [HttpGet("{id:guid}")]
    public virtual Task<PaymentDto> GetAsync(Guid id) => _appService.GetAsync(id);

    [HttpGet("by-tracking-number/{trackingNumber:long}")]
    public virtual Task<PaymentDto> GetByTrackingNumberAsync(long trackingNumber)
        => _appService.GetByTrackingNumberAsync(trackingNumber);

    [HttpGet("compatible-gateways")]
    public virtual Task<List<GatewayConfigDto>> GetCompatibleGatewaysAsync([FromQuery] string currencyCode)
        => _appService.GetCompatibleGatewaysAsync(currencyCode);

    [HttpPost("{id:guid}/manual-transfer")]
    public virtual Task<PaymentDto> SubmitManualTransferAsync(Guid id, SubmitManualTransferDto input)
        => _appService.SubmitManualTransferAsync(id, input);

    [HttpPost("{id:guid}/cancel-manual-transfer")]
    public virtual Task<PaymentDto> CancelManualTransferAsync(Guid id)
        => _appService.CancelManualTransferAsync(id);

    [HttpPost("resumable-manual-transfers")]
    public virtual Task<List<Guid>> GetResumableManualTransferIdsAsync([FromBody] List<Guid> paymentIds)
        => _appService.GetResumableManualTransferIdsAsync(paymentIds);
}
