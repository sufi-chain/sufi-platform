using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;

[Authorize(KnowledgeBasePermissions.Articles.Default)]
public class HelpDeskKbGuidanceMcpAppService :
    SufiApplicationService,
    IHelpDeskKbGuidanceMcpAppService
{
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IKBArticleRepository _articleRepository;

    public HelpDeskKbGuidanceMcpAppService(
        IHelpDeskProjectRepository projectRepository,
        IKBArticleRepository articleRepository)
    {
        _projectRepository = projectRepository;
        _articleRepository = articleRepository;
        LocalizationResource = typeof(Localization.KnowledgeBaseResource);
    }

    [SufiAiMcpTool(
        HelpDeskKbGuidanceMcpToolSeedTexts.SearchProjectGuidance,
        "Searches one explicitly selected active HelpDesk Knowledge Base project and returns complete published guidance with grounded citations.",
        Category = "HelpDesk Knowledge Base",
        RequiresPermission = true,
        PermissionName = KnowledgeBasePermissions.Articles.Default, ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual async Task<ProjectGuidanceResultDto> SearchProjectGuidanceAsync(SearchProjectGuidanceInput input)
    {
        var slug = input.ProjectSlug.Trim().ToLowerInvariant();
        var project = await _projectRepository.FindBySlugAsync(slug);
        if (project == null)
        {
            return Missing(slug, "project-not-found", L["KnowledgeBase:GuidanceProjectNotFound", slug]);
        }

        if (!project.IsActive)
        {
            return Missing(slug, "project-inactive", L["KnowledgeBase:GuidanceProjectInactive", slug]);
        }

        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (!scope.Allows(project.Id))
        {
            return Missing(slug, "project-not-found", L["KnowledgeBase:GuidanceProjectNotFound", slug]);
        }

        var terms = input.Query.Trim().Split(
            [' ', '\t', '\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var articles = await _articleRepository.GetPublishedListAsync(project.Id, includeDetails: true);
        var matches = articles
            .SelectMany(article => article.Translations.Select(translation => new { article, translation }))
            .Where(item => terms.Length == 0 || terms.Any(term =>
                item.translation.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.translation.Content.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => item.translation.Title)
            .Select(item => new ProjectGuidanceArticleDto
            {
                ArticleId = item.article.Id,
                Title = item.translation.Title,
                Slug = item.translation.Slug,
                LanguageCode = item.translation.LanguageCode,
                Content = item.translation.Content,
                Citation = KBArticleEvidenceCitation.Create(project, item.article, item.translation,
                    item.article.Versions
                        .Where(version => KBArticleEvidenceCitation.Matches(version, item.translation))
                        .OrderByDescending(version => version.VersionNumber)
                        .ThenByDescending(version => version.Id)
                        .FirstOrDefault())
            })
            .ToList();

        return new ProjectGuidanceResultDto
        {
            ProjectSlug = project.Slug,
            Status = "ok",
            Articles = matches,
            Message = matches.Count == 0 ? L["KnowledgeBase:GuidanceNoPublishedMatches"].Value : null
        };
    }

    private static ProjectGuidanceResultDto Missing(string slug, string status, string message)
    {
        return new ProjectGuidanceResultDto
        {
            ProjectSlug = slug,
            Status = status,
            Message = message
        };
    }
}
