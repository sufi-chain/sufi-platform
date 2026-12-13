using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;

public interface IKBStorageProviderResolver
{
    IKBStorageProvider Resolve(StorageType storageType);
}
