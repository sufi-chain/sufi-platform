using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.Dashboard.Settings;

public class DashboardSettingsDto
{
    public int CacheMinutes { get; set; }
}

public interface IDashboardSettingsAppService : IApplicationService
{
    Task<DashboardSettingsDto> GetAsync();
    Task UpdateAsync(DashboardSettingsDto input);
}
