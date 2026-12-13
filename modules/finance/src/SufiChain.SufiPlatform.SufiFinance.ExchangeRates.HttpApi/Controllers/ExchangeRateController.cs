using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Controllers;

[Route("api/finance/exchange-rates")]
public class ExchangeRateController : SufiControllerBase, IExchangeRateAppService
{
    private readonly IExchangeRateAppService _service;
    public ExchangeRateController(IExchangeRateAppService service) => _service = service;
    [HttpGet] public Task<PagedResultDto<ExchangeRateDto>> GetListAsync(GetExchangeRatesInput input) => _service.GetListAsync(input);
    [HttpPost("quote")] public Task<ConversionQuoteDto> CreateQuoteAsync(CreateConversionQuoteDto input) => _service.CreateQuoteAsync(input);
}

[Route("api/finance/admin/exchange-rates")]
public class AdminExchangeRateController : SufiControllerBase, IAdminExchangeRateAppService
{
    private readonly IAdminExchangeRateAppService _service;
    public AdminExchangeRateController(IAdminExchangeRateAppService service) => _service = service;
    [HttpGet] public Task<PagedResultDto<ExchangeRateDto>> GetListAsync(GetExchangeRatesInput input) => _service.GetListAsync(input);
    [HttpPost("manual")] public Task<ExchangeRateDto> CreateManualAsync(CreateManualExchangeRateDto input) => _service.CreateManualAsync(input);
    [HttpPut("manual/{id:guid}")] public Task<ExchangeRateDto> UpdateManualAsync(Guid id, UpdateManualExchangeRateDto input) => _service.UpdateManualAsync(id, input);
    [HttpDelete("manual/{id:guid}")] public Task DeleteManualAsync(Guid id) => _service.DeleteManualAsync(id);
    [HttpPost("refresh")] public Task<int> RefreshAsync() => _service.RefreshAsync();
}

[Route("api/finance/admin/exchange-rate-providers")]
public class ProviderConfigurationController : SufiControllerBase, IProviderConfigurationAppService
{
    private readonly IProviderConfigurationAppService _service;
    public ProviderConfigurationController(IProviderConfigurationAppService service) => _service = service;
    [HttpGet] public Task<PagedResultDto<ProviderConfigurationDto>> GetListAsync(GetProviderConfigurationsInput input) => _service.GetListAsync(input);
    [HttpPost] public Task<ProviderConfigurationDto> CreateAsync(CreateProviderConfigurationDto input) => _service.CreateAsync(input);
    [HttpPut("{id:guid}")] public Task<ProviderConfigurationDto> UpdateAsync(Guid id, UpdateProviderConfigurationDto input) => _service.UpdateAsync(id, input);
    [HttpPost("{id:guid}/test")] public Task<ProviderOperationResultDto> TestAsync(Guid id) => _service.TestAsync(id);
    [HttpPost("{id:guid}/refresh")] public Task<ProviderOperationResultDto> RefreshAsync(Guid id) => _service.RefreshAsync(id);
}

/// <summary>
/// SEC-20: authorize the HTTP surface only. The application service stays open for
/// in-process callers such as <c>ExchangeRateAppService</c>.
/// </summary>
[Authorize(SufiFinanceExchangeRatesPermissions.Default)]
[Route("api/finance/currency-conversion")]
public class CurrencyConversionIntegrationController : SufiControllerBase, ICurrencyConversionIntegrationService
{
    private readonly ICurrencyConversionIntegrationService _service;
    public CurrencyConversionIntegrationController(ICurrencyConversionIntegrationService service) => _service = service;
    [HttpPost("quotes")] public Task<ConversionQuoteDto> CreateQuoteAsync(CreateConversionQuoteDto input) => _service.CreateQuoteAsync(input);
    [HttpPost("quotes/{quoteId:guid}/validate")] public Task EnsureValidAsync(Guid quoteId) => _service.EnsureValidAsync(quoteId);
}
