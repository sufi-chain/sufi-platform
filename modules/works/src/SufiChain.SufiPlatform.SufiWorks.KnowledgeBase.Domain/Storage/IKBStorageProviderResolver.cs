using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public interface IKBStorageProviderResolver
{
    IKBStorageProvider Resolve(StorageType storageType);
}
