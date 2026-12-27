using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class ProjectAiWorkspaceAssignmentCacheInvalidator :
    IProjectAiWorkspaceAssignmentCacheInvalidator,
    ITransientDependency
{
    private readonly IDistributedCache<HelpDeskProjectAiWorkspaceAssignmentCacheItem> _cache;
    private readonly ICurrentTenant _currentTenant;

    public ProjectAiWorkspaceAssignmentCacheInvalidator(
        IDistributedCache<HelpDeskProjectAiWorkspaceAssignmentCacheItem> cache,
        ICurrentTenant currentTenant)
    {
        _cache = cache;
        _currentTenant = currentTenant;
    }

    public virtual Task InvalidateAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return _cache.RemoveAsync(
            HelpDeskProjectAiWorkspaceAssignmentCacheItem.CalculateCacheKey(_currentTenant.Id, projectId),
            considerUow: true,
            token: cancellationToken);
    }
}
