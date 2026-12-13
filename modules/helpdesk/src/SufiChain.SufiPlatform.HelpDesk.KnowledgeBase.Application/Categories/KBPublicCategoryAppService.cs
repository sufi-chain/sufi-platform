using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Categories;

public class KBPublicCategoryAppService : SufiApplicationService, IKBPublicCategoryAppService
{
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IKBArticleRepository _articleRepository;
    private readonly IPublicMenuAppService _publicMenuAppService;

    public KBPublicCategoryAppService(
        IHelpDeskProjectRepository projectRepository,
        IKBArticleRepository articleRepository,
        IPublicMenuAppService publicMenuAppService)
    {
        _projectRepository = projectRepository;
        _articleRepository = articleRepository;
        _publicMenuAppService = publicMenuAppService;
    }

    /// <summary>
    /// Returns categories that have a public article in the requested language.
    /// The menu localizer reads the current UI culture, so this call sets that culture
    /// to the resolved language. A missing label falls back along the menu culture chain.
    /// A language the project does not offer uses the project default language.
    /// </summary>
    [AllowAnonymous]
    public virtual async Task<List<PublicMenuItemTreeDto>> GetCategoryTreeAsync(Guid projectId, string languageCode)
    {
        var project = await _projectRepository.FindAsync(projectId);
        if (!KnowledgeBasePublicVisibility.IsProjectPubliclyVisible(project))
        {
            throw new EntityNotFoundException(typeof(HelpDeskProject));
        }

        var resolvedLanguage = ResolveLanguage(project!, languageCode);
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        List<PublicMenuItemTreeDto> tree;
        try
        {
            var culture = ResolveCulture(resolvedLanguage);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            tree = await _publicMenuAppService.GetTreeAsync(
                KnowledgeBaseConsts.CategoryMenuContextType,
                projectId,
                KnowledgeBaseConsts.CategoryMenuName);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }

        var articles = await _articleRepository.GetListAsync(includeDetails: true);
        var categoryIds = articles
            .Where(article => article.ProjectId == projectId
                && KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(project, article, resolvedLanguage))
            .Select(article => article.CategoryId)
            .ToHashSet();

        return KeepCategoriesWithArticles(tree, categoryIds);
    }

    private static string ResolveLanguage(HelpDeskProject project, string? languageCode)
    {
        if (KnowledgeBasePublicVisibility.OffersLanguage(project, languageCode))
        {
            return languageCode!.Trim();
        }

        var fallback = project.GetDefaultLanguage();
        return string.IsNullOrWhiteSpace(fallback) ? languageCode?.Trim() ?? string.Empty : fallback;
    }

    private static CultureInfo ResolveCulture(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return CultureInfo.InvariantCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(languageCode);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static List<PublicMenuItemTreeDto> KeepCategoriesWithArticles(
        IEnumerable<PublicMenuItemTreeDto> nodes,
        HashSet<Guid> categoryIds)
    {
        var kept = new List<PublicMenuItemTreeDto>();
        foreach (var node in nodes)
        {
            var children = KeepCategoriesWithArticles(node.Children, categoryIds);
            if (!categoryIds.Contains(node.Id) && children.Count == 0)
            {
                continue;
            }

            node.Children = children;
            kept.Add(node);
        }

        return kept;
    }
}
