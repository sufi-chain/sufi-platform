using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Settings;

public class FormsSettingsDto
{
    public int MaxExportRows { get; set; }
    public long MaxImportFileSizeBytes { get; set; }
    public string AgentFillSessionIdleTimeout { get; set; } = string.Empty;
    public bool AgentFillEnabled { get; set; }
}

public interface IFormsSettingsAppService : IApplicationService
{
    Task<FormsSettingsDto> GetAsync();
    Task UpdateAsync(FormsSettingsDto input);
}
