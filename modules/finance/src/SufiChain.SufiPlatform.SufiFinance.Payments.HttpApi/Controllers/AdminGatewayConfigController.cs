using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Controllers;

[Route("api/finance/admin/payment-gateways")]
public class AdminGatewayConfigController : SufiControllerBase, IAdminGatewayConfigAppService
{
    private readonly IAdminGatewayConfigAppService _appService;

    public AdminGatewayConfigController(IAdminGatewayConfigAppService appService)
    {
        _appService = appService;
    }

    [HttpGet("providers")]
    public virtual Task<List<ProviderDescriptorDto>> GetProvidersAsync() => _appService.GetProvidersAsync();

    [HttpGet("callback-origin")]
    public virtual Task<PaymentCallbackOriginDto> GetCallbackOriginAsync([FromQuery] string? providerKey = null)
        => _appService.GetCallbackOriginAsync(providerKey);

    [HttpGet]
    public virtual Task<PagedResultDto<GatewayConfigDto>> GetListAsync(GetGatewayConfigsInput input)
        => _appService.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public virtual Task<GatewayConfigDto> GetAsync(Guid id) => _appService.GetAsync(id);

    [HttpPost]
    public virtual Task<GatewayConfigDto> CreateAsync(SaveGatewayConfigDto input)
        => _appService.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public virtual Task<GatewayConfigDto> UpdateAsync(Guid id, SaveGatewayConfigDto input)
        => _appService.UpdateAsync(id, input);

    [HttpPost("{id:guid}/test")]
    public virtual Task<GatewayConfigDto> TestAsync(Guid id) => _appService.TestAsync(id);

    [HttpPut("{id:guid}/active")]
    public virtual Task SetActiveAsync(Guid id, [FromQuery] bool isActive)
        => _appService.SetActiveAsync(id, isActive);
}
