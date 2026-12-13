using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;

public class KBStorageWriteResult
{
    public StorageType StorageType { get; set; }

    public string? CommitHash { get; set; }

    public string? Branch { get; set; }

    public bool HasConflicts { get; set; }

    public bool HasMediaExportFailures { get; set; }

    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();

    public static KBStorageWriteResult LocalOnly()
    {
        return new KBStorageWriteResult
        {
            StorageType = StorageType.LocalOnly
        };
    }

    public static KBStorageWriteResult DatabaseOnly()
    {
        return new KBStorageWriteResult
        {
            StorageType = StorageType.None
        };
    }
}
