using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.Domain.Services;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

/// <summary>
/// Domain service for coordinating article content storage operations.
/// </summary>
public class KBStorageManager : DomainService
{
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IKBStorageProviderResolver _providerResolver;
    private readonly IKBStoragePolicyChecker _storagePolicyChecker;
    private readonly IClock _clock;
    private readonly ILogger<KBStorageManager> _logger;

    public KBStorageManager(
        IHelpDeskProjectRepository projectRepository,
        IKBStorageProviderResolver providerResolver,
        IKBStoragePolicyChecker storagePolicyChecker,
        IClock clock,
        ILogger<KBStorageManager> logger)
    {
        _projectRepository = projectRepository;
        _providerResolver = providerResolver;
        _storagePolicyChecker = storagePolicyChecker;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>
    /// Sync article content to storage after content update.
    /// </summary>
    public virtual async Task<KBStorageWriteResult> SyncArticleContentAsync(
        KBArticle article,
        KBArticleTranslation translation,
        string? commitMessage = null,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetProviderForProjectAsync(article.ProjectId, cancellationToken);
        var result = await provider.WriteArticleContentWithResultAsync(
            article.ProjectId,
            article.Id,
            translation.LanguageCode,
            translation.Content,
            commitMessage,
            cancellationToken);

        _logger.LogInformation(
            "Article content synced to storage: ArticleId={ArticleId}, Language={Language}, StorageType={StorageType}, CommitHash={CommitHash}",
            article.Id,
            translation.LanguageCode,
            result.StorageType,
            result.CommitHash);

        return result;
    }

    /// <summary>
    /// Load article content from storage.
    /// </summary>
    public virtual async Task<string> LoadArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetProviderForProjectAsync(projectId, cancellationToken);
        return await provider.ReadArticleContentAsync(
            projectId,
            articleId,
            languageCode,
            cancellationToken);
    }

    /// <summary>
    /// Delete article content from storage.
    /// </summary>
    public virtual async Task DeleteArticleContentAsync(
        KBArticle article,
        KBArticleTranslation translation,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetProviderForProjectAsync(article.ProjectId, cancellationToken);
        await provider.DeleteArticleContentAsync(
            article.ProjectId,
            article.Id,
            translation.LanguageCode,
            cancellationToken);

        _logger.LogInformation(
            "Article content deleted from storage: ArticleId={ArticleId}, Language={Language}",
            article.Id,
            translation.LanguageCode);
    }

    /// <summary>
    /// Check if article content exists in storage.
    /// </summary>
    public virtual async Task<bool> ArticleContentExistsAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetProviderForProjectAsync(projectId, cancellationToken);
        return await provider.ArticleContentExistsAsync(
            projectId,
            articleId,
            languageCode,
            cancellationToken);
    }

    /// <summary>
    /// Get all available languages for an article in storage.
    /// </summary>
    public virtual async Task<List<string>> GetArticleLanguagesAsync(
        Guid projectId,
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetProviderForProjectAsync(projectId, cancellationToken);
        return await provider.GetArticleLanguagesAsync(
            projectId,
            articleId,
            cancellationToken);
    }

    /// <summary>
    /// Get current storage type for a project after applying tenant/host policy.
    /// </summary>
    public virtual async Task<StorageType> GetStorageTypeAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetAsync(projectId, cancellationToken: cancellationToken);
        return await _storagePolicyChecker.GetEffectiveStorageTypeAsync(project.StorageType, cancellationToken);
    }

    public virtual async Task<KBStorageStatus> GetStatusAsync(
        Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        if (!projectId.HasValue)
        {
            return new KBStorageStatus
            {
                StorageType = StorageType.None,
                IsRepositoryAvailable = true,
                LastCheckedTime = _clock.Now
            };
        }

        var effectiveStorageType = await GetStorageTypeAsync(projectId.Value, cancellationToken);
        if (effectiveStorageType == StorageType.None)
        {
            return new KBStorageStatus
            {
                StorageType = StorageType.None,
                IsRepositoryAvailable = true,
                LastCheckedTime = _clock.Now
            };
        }

        var provider = _providerResolver.Resolve(effectiveStorageType);
        if (provider is IKBStorageStatusProvider statusProvider)
        {
            return await statusProvider.GetStatusAsync(cancellationToken);
        }

        return new KBStorageStatus
        {
            StorageType = effectiveStorageType,
            IsRepositoryAvailable = true,
            LastCheckedTime = _clock.Now
        };
    }

    public virtual async Task CreateBranchAsync(
        Guid projectId,
        string branchName,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetStatusProviderForProjectAsync(projectId, cancellationToken);
        if (provider != null)
        {
            await provider.CreateBranchAsync(branchName, cancellationToken);
        }
    }

    public virtual async Task CreateTagAsync(
        Guid projectId,
        string tagName,
        string? message = null,
        CancellationToken cancellationToken = default)
    {
        var provider = await GetStatusProviderForProjectAsync(projectId, cancellationToken);
        if (provider != null)
        {
            await provider.CreateTagAsync(tagName, message, cancellationToken);
        }
    }

    protected virtual async Task<IKBStorageProvider> GetProviderForProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var storageType = await GetStorageTypeAsync(projectId, cancellationToken);
        return _providerResolver.Resolve(storageType);
    }

    protected virtual async Task<IKBStorageStatusProvider?> GetStatusProviderForProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var storageType = await GetStorageTypeAsync(projectId, cancellationToken);
        if (storageType == StorageType.None)
        {
            return null;
        }

        var provider = _providerResolver.Resolve(storageType);
        return provider as IKBStorageStatusProvider;
    }
}

public interface IKBStorageStatusProvider
{
    Task<KBStorageStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    Task<string> CreateBranchAsync(string branchName, CancellationToken cancellationToken = default);

    Task<string> CreateTagAsync(string tagName, string? message = null, CancellationToken cancellationToken = default);
}
