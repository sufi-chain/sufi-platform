namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public enum StorageType
{    
    /// <summary>
    /// Article content is stored in the database only (no markdown files on disk or in Git).
    /// </summary>
    None = 0,

    LocalOnly = 1,

    GitBacked = 2,


}
