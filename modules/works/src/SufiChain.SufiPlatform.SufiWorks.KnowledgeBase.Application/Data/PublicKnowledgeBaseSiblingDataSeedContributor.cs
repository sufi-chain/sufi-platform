using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;

/// <summary>
/// Two published public articles in the getting-started category so related-article
/// queries have a sibling. Draft guide articles are not published. An existing
/// article with one of these slugs is not rewritten.
/// </summary>
public class PublicKnowledgeBaseSiblingDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string Language = "fa";

    protected IHelpDeskProjectRepository ProjectRepository { get; }
    protected IKBArticleRepository ArticleRepository { get; }
    protected IMenuRepository MenuRepository { get; }
    protected IMenuItemRepository MenuItemRepository { get; }
    protected KBArticleManager ArticleManager { get; }
    protected IFeatureChecker FeatureChecker { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IClock Clock { get; }

    public PublicKnowledgeBaseSiblingDataSeedContributor(
        IHelpDeskProjectRepository projectRepository,
        IKBArticleRepository articleRepository,
        IMenuRepository menuRepository,
        IMenuItemRepository menuItemRepository,
        KBArticleManager articleManager,
        IFeatureChecker featureChecker,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        ProjectRepository = projectRepository;
        ArticleRepository = articleRepository;
        MenuRepository = menuRepository;
        MenuItemRepository = menuItemRepository;
        ArticleManager = articleManager;
        FeatureChecker = featureChecker;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
        Clock = clock;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context.TenantId))
        {
            if (!await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBase))
            {
                return;
            }

            var project = await EnsureProjectAsync(context.TenantId);
            var categoryId = await EnsureCategoryAsync(project.Id, context.TenantId);
            await EnsureArticleAsync(
                project.Id,
                categoryId,
                HelpDeskVisitorSupport.ArticleSlug,
                "نمای پشتیبانی",
                "<p>نمای پشتیبانی برای بازدیدکنندگان.</p>",
                context.TenantId);
            await EnsureArticleAsync(
                project.Id,
                categoryId,
                HelpDeskVisitorSupport.SiblingArticleSlug,
                "مقاله مرتبط پشتیبانی",
                "<p>مقاله مرتبط در همین دسته.</p>",
                context.TenantId);
        }
    }

    protected virtual async Task<HelpDeskProject> EnsureProjectAsync(Guid? tenantId)
    {
        var created = false;
        var project = await ProjectRepository.FindBySlugAsync(HelpDeskVisitorSupport.GuideProjectSlug, includeDetails: false);
        if (project == null)
        {
            project = await ProjectRepository.FindBySlugAsync(HelpDeskVisitorSupport.ProjectSlug, includeDetails: false);
        }

        if (project == null)
        {
            project = new HelpDeskProject(
                GuidGenerator.Create(),
                HelpDeskVisitorSupport.ProjectName,
                HelpDeskVisitorSupport.ProjectSlug,
                tenantId);
            project.SetDescription("Public support articles.");
            project.SetStorageType(StorageType.None);
            created = true;
            await ProjectRepository.InsertAsync(project, autoSave: true);
        }

        var changed = false;
        var mayPublishProject = created || project.Slug == HelpDeskVisitorSupport.GuideProjectSlug;
        if (mayPublishProject && !project.GetIsKnowledgeBasePublic())
        {
            project.SetIsKnowledgeBasePublic(true);
            changed = true;
        }

        if (!project.GetLanguages().Any(language =>
                string.Equals(language.LanguageCode, Language, StringComparison.OrdinalIgnoreCase)))
        {
            project.AddLanguage(new HelpDeskProjectLanguageDto
            {
                LanguageCode = Language,
                DisplayName = "فارسی",
                Direction = LanguageDirection.RTL
            });
            changed = true;
        }

        if (changed)
        {
            await ProjectRepository.UpdateAsync(project, autoSave: true);
        }

        return project;
    }

    protected virtual async Task<Guid> EnsureCategoryAsync(Guid projectId, Guid? tenantId)
    {
        var menu = await MenuRepository.FindByNameAsync(
            KnowledgeBaseConsts.CategoryMenuContextType,
            projectId,
            KnowledgeBaseConsts.CategoryMenuName,
            tenantId,
            includeDetails: false);
        if (menu == null)
        {
            menu = new Menu(
                GuidGenerator.Create(),
                KnowledgeBaseConsts.CategoryMenuContextType,
                projectId,
                KnowledgeBaseConsts.CategoryMenuName,
                "دسته‌بندی‌ها",
                tenantId);
            await MenuRepository.InsertAsync(menu, autoSave: true);
        }

        var category = await MenuItemRepository.FindBySlugAsync(menu.Id, HelpDeskVisitorSupport.CategorySlug, tenantId);
        if (category != null)
        {
            return category.Id;
        }

        category = new MenuItem(
            GuidGenerator.Create(),
            menu.Id,
            "شروع کار",
            "شروع کار",
            HelpDeskVisitorSupport.CategorySlug,
            parentId: null,
            tenantId: tenantId);
        category.SetDisplayType(MenuItemDisplayType.Category);
        category.SetKind(MenuItemKind.Container);
        await MenuItemRepository.InsertAsync(category, autoSave: true);
        return category.Id;
    }

    protected virtual async Task EnsureArticleAsync(
        Guid projectId,
        Guid categoryId,
        string slug,
        string title,
        string content,
        Guid? tenantId)
    {
        var existing = await ArticleRepository.FindBySlugAsync(projectId, Language, slug, includeDetails: true);
        if (existing != null)
        {
            if (existing.Status == ArticleStatus.Draft && existing.Visibility == ArticleVisibility.Public)
            {
                ArticleManager.Publish(existing, Clock.Now);
                existing.ClearDistributedEvents();
                await ArticleRepository.UpdateAsync(existing, autoSave: true);
            }

            return;
        }

        KBArticle article;
        using (KnowledgeBasePublicationAmbient.Begin(KnowledgeBaseAutomatedCaller.Sync))
        {
            article = await ArticleManager.CreateAsync(projectId, categoryId, title, slug, content, Language, tenantId);
        }

        ArticleManager.Publish(article, Clock.Now);
        article.ClearDistributedEvents();
        await ArticleRepository.InsertAsync(article, autoSave: true);
    }
}
