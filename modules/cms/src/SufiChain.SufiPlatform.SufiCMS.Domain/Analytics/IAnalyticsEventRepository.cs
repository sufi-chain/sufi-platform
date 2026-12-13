using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics;

public interface IAnalyticsEventRepository : IRepository<AnalyticsEvent, Guid>
{
    Task<List<AnalyticsEvent>> GetListAsync(DateTime? from = null, DateTime? to = null, string? route = null, Guid? tenantId = null, CancellationToken cancellationToken = default);
}
