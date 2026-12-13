using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics
{
    public interface IPublicAnalyticsAppService : IApplicationService
    {
        Task CaptureAsync(CaptureAnalyticsEventDto input);
    }

    public interface IAnalyticsAppService : IApplicationService
    {
        Task<AnalyticsDashboardDto> GetDashboardAsync(GetAnalyticsDashboardInput input);
    }
}
