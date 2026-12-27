using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class KBStorageOptions
{
    /// <summary>
    /// Host-level Git storage mode override. Per-project storage type and tenant features are authoritative.
    /// </summary>
    public StorageType StorageType { get; set; } = StorageType.None;

    /// <summary>
    /// Local storage base path. Default: "App_Data/KnowledgeBase"
    /// </summary>
    public string LocalStoragePath { get; set; } = "App_Data/KnowledgeBase";

    /// <summary>
    /// Create directories if they don't exist. Default: true
    /// </summary>
    public bool CreateDirectoriesIfNotExist { get; set; } = true;

    /// <summary>
    /// File encoding for markdown files. Default: UTF-8
    /// </summary>
    public string FileEncoding { get; set; } = "UTF-8";

    /// <summary>
    /// Git repository path (used when StorageType is GitBacked). Phase 11.
    /// </summary>
    public string? GitRepositoryPath { get; set; }

    /// <summary>
    /// Initialize the Git repository when the configured path does not contain one.
    /// </summary>
    public bool GitInitializeIfMissing { get; set; }

    /// <summary>
    /// Git remote URL (used when StorageType is GitBacked). Phase 11.
    /// </summary>
    public string? GitRemoteUrl { get; set; }

    /// <summary>
    /// Git branch name. Default: "main". Phase 11.
    /// </summary>
    public string GitBranch { get; set; } = "main";

    /// <summary>
    /// Git author name used for KB commits.
    /// </summary>
    public string GitAuthorName { get; set; } = "Sufi HelpDesk";

    /// <summary>
    /// Git author email used for KB commits.
    /// </summary>
    public string GitAuthorEmail { get; set; } = "helpdesk@sufichain.local";

    /// <summary>
    /// Push commits to the configured remote after successful local commits.
    /// </summary>
    public bool GitAutoPush { get; set; }

    /// <summary>
    /// Export article attachments into Git alongside markdown files.
    /// </summary>
    public bool IncludeMediaInGit { get; set; }

    /// <summary>
    /// Maximum media file size exported to Git when IncludeMediaInGit is enabled.
    /// </summary>
    public long MaxGitMediaFileSize { get; set; } = 10 * 1024 * 1024;
}
