using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;

public class EfCoreKBArticleRepository :
    EfCoreRepository<IKnowledgeBaseDbContext, KBArticle, Guid>,
    IKBArticleRepository
{
    public EfCoreKBArticleRepository(IDbContextProvider<IKnowledgeBaseDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<KBArticle>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public virtual async Task<KBArticleTranslation?> FindTranslationAsync(
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbContextAsync()).ArticleTranslations
            .FirstOrDefaultAsync(
                x => x.ArticleId == articleId && x.LanguageCode == languageCode,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<KBArticle?> FindBySlugAsync(
        Guid projectId,
        string languageCode,
        string slug,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .IncludeDetails(includeDetails)
            .FirstOrDefaultAsync(x =>
                    x.ProjectId == projectId &&
                    x.Translations.Any(t => t.LanguageCode == languageCode && t.Slug == slug),
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<KBArticle>> GetPublishedListAsync(
        Guid projectId,
        string? languageCode = null,
        Guid? categoryId = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetDbSetAsync())
            .IncludeDetails(includeDetails)
            .Where(x => x.ProjectId == projectId && x.Status == ArticleStatus.Published);

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            query = query.Where(x => x.Translations.Any(t => t.LanguageCode == languageCode));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        return await query
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<KBArticle>> GetListWithTranslationsAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Include(x => x.Translations)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<KBArticle>> GetIndexableListAsync(
        Guid projectId,
        int skipCount = 0,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.ProjectId == projectId && x.Status == ArticleStatus.Published && !x.IsIndexed)
            .OrderBy(x => x.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        Guid projectId,
        string? keyword = null,
        ArticleStatus? status = null,
        string? languageCode = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetDbSetAsync()).Where(x => x.ProjectId == projectId);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x => x.Translations.Any(t => t.Title.Contains(keyword) || t.Slug.Contains(keyword)));
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            query = query.Where(x => x.Translations.Any(t => t.LanguageCode == languageCode));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }
}
