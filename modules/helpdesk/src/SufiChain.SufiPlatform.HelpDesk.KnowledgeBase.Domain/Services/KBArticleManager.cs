using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;

public class KBArticleManager : DomainService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IMenuRepository _menuRepository;
    private readonly IMenuItemRepository _menuItemRepository;
    private readonly KBSlugGenerator _slugGenerator;
    private readonly IKnowledgeBasePublicationGuard _publicationGuard;

    public KBArticleManager(
        IKBArticleRepository articleRepository,
        IMenuRepository menuRepository,
        IMenuItemRepository menuItemRepository,
        KBSlugGenerator slugGenerator,
        IKnowledgeBasePublicationGuard? publicationGuard = null)
    {
        _articleRepository = articleRepository;
        _menuRepository = menuRepository;
        _menuItemRepository = menuItemRepository;
        _slugGenerator = slugGenerator;
        _publicationGuard = publicationGuard ?? AllowKnowledgeBasePublicationGuard.Instance;
    }

    /// <summary>True when this call is an agent, AI moderator, import, or sync.</summary>
    public bool IsAutomatedPublisher => _publicationGuard.IsAutomated;

    public virtual async Task<KBArticle> CreateAsync(Guid projectId, Guid categoryId, string title, string? slug, string content, string languageCode, Guid? tenantId = null)
    {
        var normalizedSlug = _slugGenerator.GenerateSlug(string.IsNullOrWhiteSpace(slug) ? title : slug);
        await EnsureSlugUniqueAsync(projectId, languageCode, normalizedSlug);
        await EnsureCategoryExistsAsync(projectId, categoryId, tenantId);
        var article = new KBArticle(GuidGenerator.Create(), projectId, categoryId, tenantId);
        article.AddTranslation(GuidGenerator.Create(), languageCode, title, normalizedSlug, content);
        return article;
    }

    public virtual async Task<KBArticleTranslation> AddTranslationAsync(
        KBArticle article,
        string languageCode,
        string title,
        string? slug,
        string content)
    {
        if (article.Status == ArticleStatus.Archived)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CannotUpdateArchivedArticle)
                .WithData("ArticleId", article.Id);
        }

        var normalizedSlug = _slugGenerator.GenerateSlug(string.IsNullOrWhiteSpace(slug) ? title : slug);
        await EnsureSlugUniqueAsync(article.ProjectId, languageCode, normalizedSlug, article.Id);
        return article.AddTranslation(GuidGenerator.Create(), languageCode, title, normalizedSlug, content);
    }

    public virtual async Task EnsureCategoryExistsAsync(Guid projectId, Guid categoryId, Guid? tenantId = null)
    {
        var menu = await _menuRepository.FindByNameAsync(
            KnowledgeBaseConsts.CategoryMenuContextType,
            projectId,
            KnowledgeBaseConsts.CategoryMenuName,
            tenantId,
            includeDetails: false);

        if (menu == null)
        {
            throw new BusinessException(MenusErrorCodes.MenuNotFound)
                .WithData("ProjectId", projectId)
                .WithData("MenuName", KnowledgeBaseConsts.CategoryMenuName);
        }

        var category = await _menuItemRepository.FindAsync(categoryId);
        if (category == null || category.MenuId != menu.Id)
        {
            throw new BusinessException(MenusErrorCodes.MenuItemNotFound)
                .WithData("ProjectId", projectId)
                .WithData("CategoryId", categoryId);
        }
    }

    public virtual async Task ChangeSlugAsync(KBArticle article, string languageCode, string slug)
    {
        var normalizedSlug = _slugGenerator.GenerateSlug(slug);
        await EnsureSlugUniqueAsync(article.ProjectId, languageCode, normalizedSlug, article.Id);
        article.ChangeTranslationSlug(languageCode, normalizedSlug);
        article.MarkAsNotIndexed();
    }

    public virtual void Publish(KBArticle article, DateTime occurredAt)
    {
        _publicationGuard.EnsureHumanCanChangePublication();
        article.Publish(occurredAt);
    }

    public virtual void Unpublish(KBArticle article, DateTime occurredAt)
    {
        _publicationGuard.EnsureHumanCanChangePublication();
        article.Unpublish(occurredAt);
    }

    protected virtual async Task EnsureSlugUniqueAsync(Guid projectId, string languageCode, string slug, Guid? currentArticleId = null)
    {
        var existing = await _articleRepository.FindBySlugAsync(projectId, languageCode, slug);
        if (existing != null && existing.Id != currentArticleId)
        {
            throw new DuplicateArticleSlugException(projectId, languageCode, slug);
        }
    }
}
