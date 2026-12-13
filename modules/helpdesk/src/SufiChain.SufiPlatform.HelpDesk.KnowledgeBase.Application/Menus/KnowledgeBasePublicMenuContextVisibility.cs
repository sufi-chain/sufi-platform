using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Menus;

/// <summary>
/// Category menus of a knowledge-base project are anonymous only while that project is active and public.
/// </summary>
public class KnowledgeBasePublicMenuContextVisibility : IPublicMenuContextVisibility, ITransientDependency
{
    private readonly IHelpDeskProjectRepository _projectRepository;

    public KnowledgeBasePublicMenuContextVisibility(IHelpDeskProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<bool?> IsPubliclyVisibleAsync(string contextType, Guid? contextId)
    {
        if (!string.Equals(contextType, KnowledgeBaseConsts.CategoryMenuContextType, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (contextId == null)
        {
            return false;
        }

        var project = await _projectRepository.FindAsync(contextId.Value);
        return KnowledgeBasePublicVisibility.IsProjectPubliclyVisible(project);
    }
}
