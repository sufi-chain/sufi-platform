using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiWorks.Storage;

public class KBStoragePolicyChecker : IKBStoragePolicyChecker, ITransientDependency
{
    private readonly IFeatureChecker _featureChecker;

    public KBStoragePolicyChecker(IFeatureChecker featureChecker)
    {
        _featureChecker = featureChecker;
    }

    public StorageType DefaultStorageType => StorageType.None;

    public virtual async Task<IReadOnlyList<StorageType>> GetAllowedStorageTypesAsync(CancellationToken cancellationToken = default)
    {
        var allowed = new List<StorageType> { StorageType.None };

        if (await _featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBaseStorageLocalOnly))
        {
            allowed.Add(StorageType.LocalOnly);
        }

        if (await _featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBaseStorageGitBacked))
        {
            allowed.Add(StorageType.GitBacked);
        }

        return allowed;
    }

    public virtual async Task EnsureAllowedAsync(StorageType storageType, CancellationToken cancellationToken = default)
    {
        var allowed = await GetAllowedStorageTypesAsync(cancellationToken);
        if (!allowed.Contains(storageType))
        {
            throw new BusinessException(HelpDeskErrorCodes.StorageTypeNotAllowed)
                .WithData("StorageType", storageType);
        }
    }

    public virtual async Task<StorageType> GetEffectiveStorageTypeAsync(
        StorageType storageType,
        CancellationToken cancellationToken = default)
    {
        var allowed = await GetAllowedStorageTypesAsync(cancellationToken);
        return allowed.Contains(storageType) ? storageType : DefaultStorageType;
    }
}
