using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

public interface ICmsMediaUsageRepository : IRepository<CmsMediaUsage, Guid>
{
    Task<List<CmsMediaUsage>> GetListByPageAsync(Guid pageId, string? culture = null, CancellationToken cancellationToken = default);

    Task<List<CmsMediaUsage>> GetListByFileAsync(Guid fileId, CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, int>> GetPageCountsByFileAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken cancellationToken = default);
}
