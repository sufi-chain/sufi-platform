using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public class KnowledgeBaseProjectMenuInitializer : ITransientDependency
{
    private readonly IMenuRepository _menuRepository;
    private readonly MenuManager _menuManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<KnowledgeBaseProjectMenuInitializer> _logger;

    public KnowledgeBaseProjectMenuInitializer(
        IMenuRepository menuRepository,
        MenuManager menuManager,
        ICurrentTenant currentTenant,
        ILogger<KnowledgeBaseProjectMenuInitializer> logger)
    {
        _menuRepository = menuRepository;
        _menuManager = menuManager;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    public virtual async Task EnsureDefaultMenuAsync(Guid projectId, string projectName, Guid? tenantId)
    {
        using (_currentTenant.Change(tenantId))
        {
            var existing = await _menuRepository.FindByNameAsync(
                KnowledgeBaseConsts.CategoryMenuContextType,
                projectId,
                KnowledgeBaseConsts.CategoryMenuName,
                tenantId,
                includeDetails: false);

            if (existing != null)
            {
                return;
            }

            try
            {
                var displayName = string.IsNullOrWhiteSpace(projectName) ? "Menu" : projectName.Trim();
                var menu = await _menuManager.CreateMenuAsync(
                    KnowledgeBaseConsts.CategoryMenuContextType,
                    projectId,
                    KnowledgeBaseConsts.CategoryMenuName,
                    displayName,
                    tenantId);
                await _menuRepository.InsertAsync(menu, autoSave: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not create the default project menu for project {ProjectId}.", projectId);
            }
        }
    }
}
