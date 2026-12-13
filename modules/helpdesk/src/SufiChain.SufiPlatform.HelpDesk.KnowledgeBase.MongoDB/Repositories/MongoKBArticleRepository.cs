using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;

public class MongoKBArticleRepository :
    MongoDbRepository<IKnowledgeBaseMongoDbContext, KBArticle, Guid>,
    IKBArticleRepository
{
    public MongoKBArticleRepository(IMongoDbContextProvider<IKnowledgeBaseMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<KBArticle> GetAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var article = await base.GetAsync(id, includeDetails, GetCancellationToken(cancellationToken));
        return includeDetails
            ? await IncludeDetailsAsync(article, GetCancellationToken(cancellationToken))
            : article;
    }

    public override async Task<KBArticle?> FindAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var article = await base.FindAsync(id, includeDetails, GetCancellationToken(cancellationToken));
        return article != null && includeDetails
            ? await IncludeDetailsAsync(article, GetCancellationToken(cancellationToken))
            : article;
    }

    public override async Task<KBArticle> InsertAsync(
        KBArticle entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        var translations = entity.Translations.ToList();
        entity.Translations.Clear();

        var article = await base.InsertAsync(entity, autoSave, GetCancellationToken(cancellationToken));

        if (translations.Count > 0)
        {
            var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
            await dbContext.ArticleTranslations.InsertManyAsync(translations, cancellationToken: GetCancellationToken(cancellationToken));
            foreach (var translation in translations)
            {
                article.Translations.Add(translation);
            }
        }

        return article;
    }

    public override Task<KBArticle> UpdateAsync(
        KBArticle entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        return UpdateWithTranslationsAsync(entity, autoSave, cancellationToken);
    }

    protected virtual async Task<KBArticle> UpdateWithTranslationsAsync(
        KBArticle entity,
        bool autoSave,
        CancellationToken cancellationToken)
    {
        var translations = entity.Translations.ToList();
        // Versions and translations live in their own collections; do not embed loaded details into the article document.
        entity.Versions.Clear();
        entity.Translations.Clear();

        var article = await base.UpdateAsync(entity, autoSave, GetCancellationToken(cancellationToken));

        var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
        await dbContext.ArticleTranslations.DeleteManyAsync(
            x => x.ArticleId == entity.Id,
            GetCancellationToken(cancellationToken));

        if (translations.Count > 0)
        {
            await dbContext.ArticleTranslations.InsertManyAsync(translations, cancellationToken: GetCancellationToken(cancellationToken));
            foreach (var translation in translations)
            {
                article.Translations.Add(translation);
            }
        }

        return article;
    }

    public virtual async Task<KBArticleTranslation?> FindTranslationAsync(
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        return await dbContext.ArticleTranslations
            .AsQueryable()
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
        var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
        var translation = await dbContext.ArticleTranslations
            .AsQueryable()
            .FirstOrDefaultAsync(
                x => x.LanguageCode == languageCode && x.Slug == slug,
                GetCancellationToken(cancellationToken));

        if (translation == null)
        {
            return null;
        }

        var article = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(
                x => x.Id == translation.ArticleId && x.ProjectId == projectId,
                GetCancellationToken(cancellationToken));

        if (article == null)
        {
            return null;
        }

        return article != null && includeDetails
            ? await IncludeDetailsAsync(article, GetCancellationToken(cancellationToken))
            : article;
    }

    public virtual async Task<List<KBArticle>> GetPublishedListAsync(
        Guid projectId,
        string? languageCode = null,
        Guid? categoryId = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.ProjectId == projectId && x.Status == ArticleStatus.Published);

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
            var articleIds = await dbContext.ArticleTranslations.AsQueryable()
                .Where(x => x.LanguageCode == languageCode)
                .Select(x => x.ArticleId)
                .ToListAsync(GetCancellationToken(cancellationToken));
            query = query.Where(x => articleIds.Contains(x.Id));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        var articles = await query
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (!includeDetails)
        {
            return articles;
        }

        var result = new List<KBArticle>(articles.Count);
        foreach (var article in articles)
        {
            result.Add(await IncludeDetailsAsync(article, GetCancellationToken(cancellationToken)));
        }

        return result;
    }

    public virtual async Task<List<KBArticle>> GetListWithTranslationsAsync(CancellationToken cancellationToken = default)
    {
        var token = GetCancellationToken(cancellationToken);
        var articles = await (await GetQueryableAsync(token)).ToListAsync(token);
        if (articles.Count == 0)
        {
            return articles;
        }

        var dbContext = await GetDbContextAsync(token);
        var ids = articles.Select(x => x.Id).ToList();
        var translations = await dbContext.ArticleTranslations
            .AsQueryable()
            .Where(x => ids.Contains(x.ArticleId))
            .ToListAsync(token);
        var byArticle = translations
            .GroupBy(x => x.ArticleId)
            .ToDictionary(x => x.Key, x => x.ToList());

        foreach (var article in articles)
        {
            if (!byArticle.TryGetValue(article.Id, out var articleTranslations))
            {
                continue;
            }

            article.Translations.Clear();
            foreach (var translation in articleTranslations)
            {
                article.Translations.Add(translation);
            }
        }

        return articles;
    }

    public virtual async Task<List<KBArticle>> GetIndexableListAsync(
        Guid projectId,
        int skipCount = 0,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.ProjectId == projectId);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
            var articleIds = await dbContext.ArticleTranslations.AsQueryable()
                .Where(x => x.Title.Contains(keyword) || x.Slug.Contains(keyword))
                .Select(x => x.ArticleId)
                .ToListAsync(GetCancellationToken(cancellationToken));
            query = query.Where(x => articleIds.Contains(x.Id));
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
            var articleIds = await dbContext.ArticleTranslations.AsQueryable()
                .Where(x => x.LanguageCode == languageCode)
                .Select(x => x.ArticleId)
                .ToListAsync(GetCancellationToken(cancellationToken));
            query = query.Where(x => articleIds.Contains(x.Id));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual async Task<KBArticle> IncludeDetailsAsync(KBArticle article, CancellationToken cancellationToken)
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var versions = await dbContext.ArticleVersions
            .AsQueryable()
            .Where(x => x.ArticleId == article.Id)
            .OrderByDescending(x => x.VersionNumber)
            .ToListAsync(cancellationToken);

        var translations = await dbContext.ArticleTranslations
            .AsQueryable()
            .Where(x => x.ArticleId == article.Id)
            .ToListAsync(cancellationToken);

        article.Versions.Clear();
        foreach (var version in versions)
        {
            article.Versions.Add(version);
        }

        article.Translations.Clear();
        foreach (var translation in translations)
        {
            article.Translations.Add(translation);
        }

        return article;
    }
}
