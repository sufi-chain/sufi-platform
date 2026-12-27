using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KBArticleVersionAppService : SufiApplicationService, IKBArticleVersionAppService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IKBArticleVersionRepository _versionRepository;
    private readonly KBStorageManager _storageManager;
    private readonly KBArticleManager _articleManager;

    public KBArticleVersionAppService(
        IKBArticleRepository articleRepository,
        IKBArticleVersionRepository versionRepository,
        KBStorageManager storageManager,
        KBArticleManager articleManager)
    {
        _articleRepository = articleRepository;
        _versionRepository = versionRepository;
        _storageManager = storageManager;
        _articleManager = articleManager;
    }

    [Authorize(KnowledgeBasePermissions.Articles.ViewHistory)]
    public virtual async Task<PagedResultDto<KBArticleVersionListDto>> GetVersionsAsync(Guid articleId, PagedAndSortedResultRequestDto input)
    {
        await EnsureArticleExistsAsync(articleId);

        var versions = await _versionRepository.GetByArticleAsync(articleId);
        if (versions.Count == 0)
        {
            versions = await RecordCurrentArticleVersionsAsync(articleId);
        }
        var query = ApplySorting(versions.AsEnumerable(), input.Sorting);
        var totalCount = query.LongCount();
        var items = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(MapToListDto)
            .ToList();

        return new PagedResultDto<KBArticleVersionListDto>(totalCount, items);
    }

    [Authorize(KnowledgeBasePermissions.Articles.ViewHistory)]
    public virtual async Task<KBArticleVersionDto> GetVersionAsync(Guid articleId, int versionNumber)
    {
        await EnsureArticleExistsAsync(articleId);

        var version = await _versionRepository.FindByVersionNumberAsync(articleId, versionNumber);
        if (version == null)
        {
            throw new ArticleVersionNotFoundException(articleId, versionNumber);
        }

        return MapToDto(version);
    }

    [Authorize(KnowledgeBasePermissions.Articles.ViewHistory)]
    public virtual async Task<CompareVersionsDto> CompareVersionsAsync(Guid articleId, CompareKBArticleVersionsInput input)
    {
        var source = await GetVersionAsync(articleId, input.SourceVersionNumber);
        var target = await GetVersionAsync(articleId, input.TargetVersionNumber);

        return new CompareVersionsDto
        {
            Source = source,
            Target = target,
            SourceContent = source.Content,
            TargetContent = target.Content
        };
    }

    [Authorize(KnowledgeBasePermissions.Articles.Restore)]
    public virtual async Task<KBArticleVersionDto> RestoreAsync(Guid articleId, int versionNumber)
    {
        var article = await _articleRepository.GetAsync(articleId, includeDetails: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);

        var version = await _versionRepository.FindByVersionNumberAsync(articleId, versionNumber);
        if (version == null)
        {
            throw new ArticleVersionNotFoundException(articleId, versionNumber);
        }

        if (await ShouldStageRestoreAsync(article))
        {
            var current = article.GetTranslation(version.LanguageCode);
            var pending = new KBArticleVersion(
                GuidGenerator.Create(),
                article.Id,
                version.LanguageCode,
                article.NextVersionNumber,
                version.Title,
                version.Content,
                KnowledgeBasePendingPublication.FormatCommit(current.Slug, article.Visibility, article.CategoryId),
                gitCommitHash: null,
                createdBy: CurrentUser.Id,
                publishedTime: null,
                tenantId: article.TenantId,
                isDraft: true,
                authorName: CurrentAuthorName());
            article.AddVersion(pending);
            await _versionRepository.InsertAsync(pending);
            await _articleRepository.UpdateAsync(article);
            return MapToDto(pending);
        }

        article.UpdateTranslation(version.LanguageCode, version.Title, version.Content, Clock.Now);
        var commitMessage = $"Restored version {versionNumber}";
        var translation = article.GetTranslation(version.LanguageCode);
        var storageResult = await _storageManager.SyncArticleContentAsync(article, translation, commitMessage);

        var restoredVersion = KBArticleVersion.CreateFromArticle(
            GuidGenerator.Create(),
            article,
            translation,
            commitMessage,
            storageResult.CommitHash,
            CurrentUser.Id,
            Clock.Now,
            isDraft: false,
            authorName: CurrentAuthorName());

        article.AddVersion(restoredVersion);
        await _versionRepository.InsertAsync(restoredVersion);
        await _articleRepository.UpdateAsync(article);

        return MapToDto(restoredVersion);
    }

    protected virtual async Task<bool> ShouldStageRestoreAsync(KBArticle article)
    {
        if (article.Status != ArticleStatus.Published)
        {
            return false;
        }

        var settings = LazyServiceProvider?.LazyGetService<ISettingProvider>();
        var raw = settings == null
            ? null
            : await settings.GetOrNullAsync(HelpDeskSettings.KnowledgeBasePublishingRequireApproval);
        if (!string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (_articleManager.IsAutomatedPublisher)
        {
            return true;
        }

        var checker = LazyServiceProvider?.LazyGetService<IPermissionChecker>();
        return checker != null && !await checker.IsGrantedAsync(KnowledgeBasePermissions.Articles.Publish);
    }

    protected virtual KBArticleVersionDto MapToDto(KBArticleVersion version)
    {
        return new KBArticleVersionDto
        {
            Id = version.Id,
            ArticleId = version.ArticleId,
            LanguageCode = version.LanguageCode,
            VersionNumber = version.VersionNumber,
            Title = version.Title,
            Content = version.Content,
            CommitMessage = version.CommitMessage,
            GitCommitHash = version.GitCommitHash,
            CreatedBy = version.CreatedBy,
            AuthorName = version.AuthorName,
            CreationTime = version.CreationTime,
            PublishedTime = version.PublishedTime,
            IsDraft = version.IsDraft
        };
    }

    protected virtual KBArticleVersionListDto MapToListDto(KBArticleVersion version)
    {
        return new KBArticleVersionListDto
        {
            Id = version.Id,
            ArticleId = version.ArticleId,
            LanguageCode = version.LanguageCode,
            VersionNumber = version.VersionNumber,
            Title = version.Title,
            CommitMessage = version.CommitMessage,
            GitCommitHash = version.GitCommitHash,
            CreatedBy = version.CreatedBy,
            AuthorName = version.AuthorName,
            CreationTime = version.CreationTime,
            PublishedTime = version.PublishedTime,
            IsDraft = version.IsDraft
        };
    }

    protected virtual string? CurrentAuthorName()
    {
        var fullName = string.Join(
            ' ',
            new[] { CurrentUser.Name, CurrentUser.SurName }.Where(part => !string.IsNullOrWhiteSpace(part)));
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName;
        }

        return string.IsNullOrWhiteSpace(CurrentUser.UserName) ? null : CurrentUser.UserName;
    }

    protected virtual IEnumerable<KBArticleVersion> ApplySorting(IEnumerable<KBArticleVersion> query, string? sorting)
    {
        return sorting?.Trim().ToLowerInvariant() switch
        {
            "versionnumber" => query.OrderBy(x => x.VersionNumber),
            "creationtime" => query.OrderBy(x => x.CreationTime),
            "creationtime desc" => query.OrderByDescending(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.VersionNumber)
        };
    }

    protected virtual async Task EnsureArticleExistsAsync(Guid articleId)
    {
        var article = await _articleRepository.GetAsync(articleId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
    }

    /// <summary>
    /// Published and draft articles created before version recording still need a
    /// first snapshot so the editor Versions panel is not empty (HDK-23).
    /// </summary>
    protected virtual async Task<List<KBArticleVersion>> RecordCurrentArticleVersionsAsync(Guid articleId)
    {
        var article = await _articleRepository.GetAsync(articleId, includeDetails: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        if (article.Translations.Count == 0)
        {
            return [];
        }

        foreach (var translation in article.Translations)
        {
            var version = KBArticleVersion.CreateFromArticle(
                GuidGenerator.Create(),
                article,
                translation,
                "Initial snapshot",
                gitCommitHash: null,
                CurrentUser.Id,
                Clock.Now,
                isDraft: article.Status != ArticleStatus.Published,
                authorName: CurrentAuthorName());
            article.AddVersion(version);
            await _versionRepository.InsertAsync(version);
        }

        await _articleRepository.UpdateAsync(article);
        return await _versionRepository.GetByArticleAsync(articleId);
    }
}
