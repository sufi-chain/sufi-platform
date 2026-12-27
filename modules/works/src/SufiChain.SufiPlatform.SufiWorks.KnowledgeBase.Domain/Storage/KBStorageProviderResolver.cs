using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class KBStorageProviderResolver : IKBStorageProviderResolver, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public KBStorageProviderResolver(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public virtual IKBStorageProvider Resolve(StorageType storageType)
    {
        return storageType switch
        {
            StorageType.LocalOnly => _serviceProvider.GetRequiredService<LocalOnlyStorageProvider>(),
            StorageType.GitBacked => _serviceProvider.GetRequiredService<GitBackedStorageProvider>(),
            _ => _serviceProvider.GetRequiredService<DatabaseOnlyStorageProvider>()
        };
    }
}
