using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.Settings;

public interface IExternalAuthSettingsAppService : IApplicationService
{
    Task<ExternalAuthSettingsDto> GetAsync();

    Task UpdateAsync(UpdateExternalAuthSettingsDto input);
}
