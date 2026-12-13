using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Manages the per-hooshvare knowledge library (<see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/>).
/// Uploaded files are converted to Markdown and RAG-indexed in the hooshvare's workspace.
/// </summary>
public interface IHooshvareKnowledgeLibraryAppService : IApplicationService
{
    /// <summary>Ensures the hooshvare folder exists and returns upload placement plus file statuses.</summary>
    Task<HooshvareKnowledgeLibraryDto> GetAsync(Guid hooshvareId);

    /// <summary>Queues conversion and indexing for files just uploaded into the library.</summary>
    Task<HooshvareKnowledgeLibraryDto> RegisterUploadsAsync(Guid hooshvareId, RegisterHooshvareKnowledgeUploadsInput input);

    /// <summary>Removes vectors, the derived Markdown, and the original file.</summary>
    Task DeleteFileAsync(Guid hooshvareId, Guid fileId);

    /// <summary>
    /// Re-queues indexing for every file in the library and returns the queued count. Unchanged files reuse their
    /// derived Markdown; <paramref name="forceReconvert"/> converts every file again (spends vision/chat tokens).
    /// </summary>
    Task<int> ReindexAsync(Guid hooshvareId, bool forceReconvert = false);
}
