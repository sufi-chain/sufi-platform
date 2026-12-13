using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Settings;

public class HooshvareGatewaySettingsDto
{
    public int MaxAttempts { get; set; }
    public int BaseDelayMs { get; set; }
    public int MaxDelayMs { get; set; }
    public int RetryBudgetPercent { get; set; }
    public int BreakerErrorRatePercent { get; set; }
    public int BreakerMinimumSamples { get; set; }
    public int BreakerWindow { get; set; }
    public int BreakerOpenSeconds { get; set; }
    public int MaxToolRounds { get; set; }
    public int MaxTurnSeconds { get; set; }
}

public interface IHooshvareGatewaySettingsAppService : IApplicationService
{
    Task<HooshvareGatewaySettingsDto> GetAsync();
    Task UpdateAsync(HooshvareGatewaySettingsDto input);
}
