using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class LocalOnlyStorageProvider : DomainService, IKBStorageProvider
{
    private readonly KBStorageOptions _options;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly ILogger<LocalOnlyStorageProvider> _logger;

    public LocalOnlyStorageProvider(
        IOptions<KBStorageOptions> options,
        IHelpDeskProjectRepository projectRepository,
        ILogger<LocalOnlyStorageProvider> logger)
    {
        _options = options.Value;
        _projectRepository = projectRepository;
        _logger = logger;
    }

    public virtual async Task<string> ReadArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode);

        if (!File.Exists(filePath))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleContentNotFound)
                .WithData("ArticleId", articleId)
                .WithData("LanguageCode", languageCode)
                .WithData("FilePath", filePath);
        }

        try
        {
            var encoding = Encoding.GetEncoding(_options.FileEncoding);
            return await File.ReadAllTextAsync(filePath, encoding, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read article content from {FilePath}", filePath);
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageReadFailed)
                .WithData("ArticleId", articleId)
                .WithData("LanguageCode", languageCode);
        }
    }

    public virtual async Task WriteArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        string content,
        string? commitMessage = null,
        CancellationToken cancellationToken = default)
    {
        await WriteArticleContentWithResultAsync(projectId, articleId, languageCode, content, commitMessage, cancellationToken);
    }

    public virtual async Task<KBStorageWriteResult> WriteArticleContentWithResultAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        string content,
        string? commitMessage = null,
        CancellationToken cancellationToken = default)
    {
        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode);
        var directory = Path.GetDirectoryName(filePath);

        if (_options.CreateDirectoriesIfNotExist && !string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        try
        {
            var encoding = Encoding.GetEncoding(_options.FileEncoding);
            await File.WriteAllTextAsync(filePath, content, encoding, cancellationToken);
            _logger.LogInformation("Article content written to {FilePath}", filePath);
            return KBStorageWriteResult.LocalOnly();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write article content to {FilePath}", filePath);
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageWriteFailed)
                .WithData("ArticleId", articleId)
                .WithData("LanguageCode", languageCode);
        }
    }

    public virtual async Task DeleteArticleContentAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode);

        if (!File.Exists(filePath))
        {
            return; // Already deleted
        }

        try
        {
            File.Delete(filePath);
            _logger.LogInformation("Article content deleted from {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete article content from {FilePath}", filePath);
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageDeleteFailed)
                .WithData("ArticleId", articleId)
                .WithData("LanguageCode", languageCode);
        }
    }

    public virtual async Task<bool> ArticleContentExistsAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode);
        return File.Exists(filePath);
    }

    public virtual async Task<List<string>> GetArticleLanguagesAsync(
        Guid projectId,
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetAsync(projectId, cancellationToken: cancellationToken);
        var projectSlug = SanitizeForFileSystem(project.Name);
        var articleDirectory = Path.Combine(_options.LocalStoragePath, projectSlug, articleId.ToString());

        if (!Directory.Exists(articleDirectory))
        {
            return new List<string>();
        }

        var languages = new List<string>();
        var files = Directory.GetFiles(articleDirectory, "*.md");

        foreach (var file in files)
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            if (!string.IsNullOrEmpty(fileName))
            {
                languages.Add(fileName);
            }
        }

        return languages;
    }

    public virtual StorageType GetStorageType()
    {
        return StorageType.LocalOnly;
    }

    protected virtual async Task<string> GetArticleFilePathAsync(
        Guid projectId,
        Guid articleId,
        string languageCode)
    {
        var project = await _projectRepository.GetAsync(projectId);
        var projectSlug = SanitizeForFileSystem(project.Name);
        var languageSlug = SanitizeForFileSystem(languageCode);

        // Path: {LocalStoragePath}/{projectSlug}/{articleId}/{languageCode}.md
        return Path.Combine(
            _options.LocalStoragePath,
            projectSlug,
            articleId.ToString(),
            $"{languageSlug}.md");
    }

    protected virtual string SanitizeForFileSystem(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return "default";
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(input
            .Where(c => !invalidChars.Contains(c))
            .ToArray());

        return string.IsNullOrWhiteSpace(sanitized) ? "default" : sanitized;
    }
}
