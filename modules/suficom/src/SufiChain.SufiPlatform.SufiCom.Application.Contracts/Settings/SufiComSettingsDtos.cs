using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Settings;

public class SufiComSettingsDto
{
    public int LogRetentionDays { get; set; }
    public int DefaultTimeoutSeconds { get; set; }
}

public interface ISufiComSettingsAppService : IApplicationService
{
    Task<SufiComSettingsDto> GetAsync();
    Task UpdateAsync(SufiComSettingsDto input);
}
