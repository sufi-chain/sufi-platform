using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Settings;

public class CmsSettingsDto
{
    public string HooshvareSiteBuilder { get; set; } = string.Empty;
    public string HooshvareWriter { get; set; } = string.Empty;
    public string HooshvareSiteOps { get; set; } = string.Empty;
    public bool EngagementEnabled { get; set; }
    public bool PublicHostTenantSites { get; set; }
}

public interface ICmsSettingsAppService : IApplicationService
{
    Task<CmsSettingsDto> GetAsync();
    Task UpdateAsync(CmsSettingsDto input);
}
