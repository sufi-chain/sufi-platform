using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public interface IExchangeRateAppService : IApplicationService
{
    Task<PagedResultDto<ExchangeRateDto>> GetListAsync(GetExchangeRatesInput input);
    Task<ConversionQuoteDto> CreateQuoteAsync(CreateConversionQuoteDto input);
}

public interface IAdminExchangeRateAppService : IApplicationService
{
    Task<PagedResultDto<ExchangeRateDto>> GetListAsync(GetExchangeRatesInput input);
    Task<ExchangeRateDto> CreateManualAsync(CreateManualExchangeRateDto input);
    Task<ExchangeRateDto> UpdateManualAsync(Guid id, UpdateManualExchangeRateDto input);
    Task DeleteManualAsync(Guid id);
    Task<int> RefreshAsync();
}

public interface IProviderConfigurationAppService : IApplicationService
{
    Task<PagedResultDto<ProviderConfigurationDto>> GetListAsync(GetProviderConfigurationsInput input);
    Task<ProviderConfigurationDto> CreateAsync(CreateProviderConfigurationDto input);
    Task<ProviderConfigurationDto> UpdateAsync(Guid id, UpdateProviderConfigurationDto input);
    Task<ProviderOperationResultDto> TestAsync(Guid id);
    Task<ProviderOperationResultDto> RefreshAsync(Guid id);
}

public interface ICurrencyConversionIntegrationService : IApplicationService
{
    Task<ConversionQuoteDto> CreateQuoteAsync(CreateConversionQuoteDto input);
    Task EnsureValidAsync(Guid quoteId);
}
