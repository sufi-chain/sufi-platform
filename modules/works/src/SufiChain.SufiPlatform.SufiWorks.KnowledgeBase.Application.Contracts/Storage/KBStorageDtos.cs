using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class KBStorageStatusDto
{
    public StorageType StorageType { get; set; }

    public string? RepositoryPath { get; set; }

    public string? RemoteUrl { get; set; }

    public string? CurrentBranch { get; set; }

    public bool AutoPush { get; set; }

    public bool IncludeMediaInGit { get; set; }

    public bool IsRepositoryAvailable { get; set; }

    public bool IsDirty { get; set; }

    public bool HasConflicts { get; set; }

    public string? HeadCommitHash { get; set; }

    public DateTime? LastCheckedTime { get; set; }

    public IReadOnlyList<string> Branches { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
}

public class CreateGitBranchInput
{
    public Guid? ProjectId { get; set; }

    public string BranchName { get; set; } = string.Empty;
}

public class CreateGitTagInput
{
    public Guid? ProjectId { get; set; }

    public string TagName { get; set; } = string.Empty;

    public string? Message { get; set; }
}
