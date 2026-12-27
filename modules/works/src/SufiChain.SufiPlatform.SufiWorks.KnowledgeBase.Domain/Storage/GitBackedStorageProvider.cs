using System.Text;
using LibGit2Sharp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class GitBackedStorageProvider : DomainService, IKBStorageProvider, IKBStorageStatusProvider
{
    private readonly KBStorageOptions _options;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly ILogger<GitBackedStorageProvider> _logger;

    public GitBackedStorageProvider(
        IOptions<KBStorageOptions> options,
        IHelpDeskProjectRepository projectRepository,
        ILogger<GitBackedStorageProvider> logger)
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
        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode, cancellationToken);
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
            _logger.LogError(ex, "Failed to read Git-backed article content from {FilePath}", filePath);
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
        ValidateOptions();
        var repositoryPath = EnsureRepository();

        using var repository = new Repository(repositoryPath);
        CheckoutConfiguredBranch(repository);
        EnsureNoConflicts(repository);
        EnsureNoUnrelatedDirtyFiles(repository);

        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode, cancellationToken);
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        try
        {
            var encoding = Encoding.GetEncoding(_options.FileEncoding);
            await File.WriteAllTextAsync(filePath, content, encoding, cancellationToken);
            var relativeFilePath = NormalizeRelativePath(Path.GetRelativePath(repository.Info.WorkingDirectory, filePath));
            Commands.Stage(repository, relativeFilePath);

            var warnings = new List<string>();
            if (_options.IncludeMediaInGit)
            {
                warnings.Add("Media export hook is enabled; binary export is deferred to FileManager stream integration.");
            }

            var commitHash = CommitIfNeeded(repository, commitMessage ?? $"Update KB article {articleId}");
            if (!string.IsNullOrWhiteSpace(commitHash) && _options.GitAutoPush)
            {
                Push(repository);
            }

            return new KBStorageWriteResult
            {
                StorageType = StorageType.GitBacked,
                CommitHash = commitHash,
                Branch = repository.Head.FriendlyName,
                HasMediaExportFailures = warnings.Count > 0,
                Warnings = warnings
            };
        }
        catch (BusinessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write Git-backed article content for ArticleId={ArticleId}", articleId);
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitCommitFailed)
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
        ValidateOptions();
        var repositoryPath = EnsureRepository();
        using var repository = new Repository(repositoryPath);
        CheckoutConfiguredBranch(repository);
        EnsureNoConflicts(repository);
        EnsureNoUnrelatedDirtyFiles(repository);

        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode, cancellationToken);
        if (!File.Exists(filePath))
        {
            return;
        }

        File.Delete(filePath);
        Commands.Stage(repository, NormalizeRelativePath(Path.GetRelativePath(repository.Info.WorkingDirectory, filePath)));
        CommitIfNeeded(repository, $"Delete KB article {articleId}");
    }

    public virtual async Task<bool> ArticleContentExistsAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var filePath = await GetArticleFilePathAsync(projectId, articleId, languageCode, cancellationToken);
        return File.Exists(filePath);
    }

    public virtual async Task<List<string>> GetArticleLanguagesAsync(
        Guid projectId,
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetAsync(projectId, cancellationToken: cancellationToken);
        var articleDirectory = Path.Combine(GetContentRoot(), SanitizeForFileSystem(project.Name), articleId.ToString());
        if (!Directory.Exists(articleDirectory))
        {
            return new List<string>();
        }

        return Directory.GetFiles(articleDirectory, "*.md")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToList();
    }

    public virtual StorageType GetStorageType()
    {
        return StorageType.GitBacked;
    }

    public virtual Task<KBStorageStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var warnings = new List<string>();
        try
        {
            ValidateOptions();
            var repositoryPath = EnsureRepository();
            using var repository = new Repository(repositoryPath);
            var status = repository.RetrieveStatus(new StatusOptions());

            return Task.FromResult(new KBStorageStatus
            {
                StorageType = StorageType.GitBacked,
                RepositoryPath = repositoryPath,
                RemoteUrl = _options.GitRemoteUrl,
                CurrentBranch = repository.Head.FriendlyName,
                AutoPush = _options.GitAutoPush,
                IncludeMediaInGit = _options.IncludeMediaInGit,
                IsRepositoryAvailable = true,
                IsDirty = status.IsDirty,
                HasConflicts = status.Any(x => x.State.HasFlag(FileStatus.Conflicted)),
                HeadCommitHash = repository.Head.Tip?.Sha,
                LastCheckedTime = DateTime.UtcNow,
                Branches = repository.Branches.Select(x => x.FriendlyName).OrderBy(x => x).ToList(),
                Tags = repository.Tags.Select(x => x.FriendlyName).OrderByDescending(x => x).ToList(),
                Warnings = warnings
            });
        }
        catch (Exception ex)
        {
            warnings.Add(ex.Message);
            return Task.FromResult(new KBStorageStatus
            {
                StorageType = StorageType.GitBacked,
                RepositoryPath = _options.GitRepositoryPath,
                RemoteUrl = _options.GitRemoteUrl,
                CurrentBranch = _options.GitBranch,
                AutoPush = _options.GitAutoPush,
                IncludeMediaInGit = _options.IncludeMediaInGit,
                IsRepositoryAvailable = false,
                LastCheckedTime = DateTime.UtcNow,
                Warnings = warnings
            });
        }
    }

    public virtual Task<string> CreateBranchAsync(string branchName, CancellationToken cancellationToken = default)
    {
        ValidateBranchName(branchName);
        using var repository = new Repository(EnsureRepository());
        var branch = repository.Branches[branchName] ?? repository.CreateBranch(branchName);
        Commands.Checkout(repository, branch);
        return Task.FromResult(branch.FriendlyName);
    }

    public virtual Task<string> CreateTagAsync(string tagName, string? message = null, CancellationToken cancellationToken = default)
    {
        ValidateBranchName(tagName);
        using var repository = new Repository(EnsureRepository());
        var signature = CreateSignature();
        var tag = repository.Tags[tagName] ?? repository.ApplyTag(tagName, signature, message ?? tagName);
        return Task.FromResult(tag.FriendlyName);
    }

    protected virtual string EnsureRepository()
    {
        ValidateOptions();
        var repositoryPath = _options.GitRepositoryPath!;
        Directory.CreateDirectory(repositoryPath);

        if (!Repository.IsValid(repositoryPath))
        {
            if (!_options.GitInitializeIfMissing)
            {
                throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitRepositoryInvalid)
                    .WithData("RepositoryPath", repositoryPath);
            }

            Repository.Init(repositoryPath);
        }

        return repositoryPath;
    }

    protected virtual void CheckoutConfiguredBranch(Repository repository)
    {
        var branchName = _options.GitBranch;
        ValidateBranchName(branchName);
        var branch = repository.Branches[branchName] ?? repository.CreateBranch(branchName);
        Commands.Checkout(repository, branch);
    }

    protected virtual string? CommitIfNeeded(Repository repository, string commitMessage)
    {
        var status = repository.RetrieveStatus(new StatusOptions());
        if (!status.IsDirty)
        {
            return repository.Head.Tip?.Sha;
        }

        var signature = CreateSignature();
        var commit = repository.Commit(commitMessage, signature, signature);
        return commit.Sha;
    }

    protected virtual void Push(Repository repository)
    {
        if (repository.Head.IsRemote || string.IsNullOrWhiteSpace(repository.Head.UpstreamBranchCanonicalName))
        {
            return;
        }

        repository.Network.Push(repository.Head, new PushOptions());
    }

    protected virtual void EnsureNoConflicts(Repository repository)
    {
        var conflicts = repository.RetrieveStatus(new StatusOptions())
            .Where(x => x.State.HasFlag(FileStatus.Conflicted))
            .Select(x => x.FilePath)
            .ToList();

        if (conflicts.Count > 0)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitConflictDetected)
                .WithData("Conflicts", string.Join(", ", conflicts));
        }
    }

    protected virtual void EnsureNoUnrelatedDirtyFiles(Repository repository)
    {
        var dirtyFiles = repository.RetrieveStatus(new StatusOptions())
            .Where(x => x.State != FileStatus.Ignored && x.State != FileStatus.Unaltered)
            .Select(x => x.FilePath)
            .ToList();

        if (dirtyFiles.Count > 0)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitWorkingTreeDirty)
                .WithData("DirtyFiles", string.Join(", ", dirtyFiles));
        }
    }

    protected virtual Signature CreateSignature()
    {
        return new Signature(_options.GitAuthorName, _options.GitAuthorEmail, DateTimeOffset.UtcNow);
    }

    protected virtual async Task<string> GetArticleFilePathAsync(
        Guid projectId,
        Guid articleId,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetAsync(projectId, cancellationToken: cancellationToken);
        return Path.Combine(
            GetContentRoot(),
            SanitizeForFileSystem(project.Name),
            articleId.ToString(),
            $"{SanitizeForFileSystem(languageCode)}.md");
    }

    protected virtual string GetContentRoot()
    {
        return Path.Combine(EnsureRepository(), "articles");
    }

    protected virtual void ValidateOptions()
    {
        if (string.IsNullOrWhiteSpace(_options.GitRepositoryPath))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitRepositoryInvalid);
        }

        ValidateBranchName(_options.GitBranch);
    }

    protected virtual void ValidateBranchName(string branchName)
    {
        if (string.IsNullOrWhiteSpace(branchName) || branchName.Contains("..", StringComparison.Ordinal) || branchName.Any(char.IsWhiteSpace))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitBranchInvalid)
                .WithData("BranchName", branchName);
        }
    }

    protected virtual string SanitizeForFileSystem(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return "default";
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(input.Where(c => !invalidChars.Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "default" : sanitized;
    }

    protected virtual string NormalizeRelativePath(string path)
    {
        return path.Replace(Path.DirectorySeparatorChar, '/');
    }
}
