using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;

/// <summary>
/// Resolves tenant/host Knowledge Base storage policy from edition features.
/// </summary>
public interface IKBStoragePolicyChecker
{
    StorageType DefaultStorageType { get; }

    Task<IReadOnlyList<StorageType>> GetAllowedStorageTypesAsync(CancellationToken cancellationToken = default);

    Task EnsureAllowedAsync(StorageType storageType, CancellationToken cancellationToken = default);

    Task<StorageType> GetEffectiveStorageTypeAsync(StorageType storageType, CancellationToken cancellationToken = default);
}
