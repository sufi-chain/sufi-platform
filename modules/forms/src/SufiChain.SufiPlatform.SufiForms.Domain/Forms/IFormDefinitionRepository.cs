using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Repository contract for <see cref="FormDefinition"/> aggregates.
/// </summary>
public interface IFormDefinitionRepository : IRepository<FormDefinition, Guid>
{
    /// <summary>Finds a definition by its stable <paramref name="key"/> within the current tenant.</summary>
    Task<FormDefinition?> FindByKeyAsync(string key, bool includeDetails = true, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a definition by key; throws if not found.</summary>
    Task<FormDefinition> GetByKeyAsync(string key, bool includeDetails = true, CancellationToken cancellationToken = default);

    /// <summary>Returns all definitions in the given publish state.</summary>
    Task<List<FormDefinition>> GetListByStateAsync(FormPublishState state, bool includeDetails = false, CancellationToken cancellationToken = default);

    /// <summary>Returns all published, active definitions for the current tenant.</summary>
    Task<List<FormDefinition>> GetPublishedAsync(bool includeDetails = false, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a <paramref name="key"/> is already taken (optionally excluding a specific id).</summary>
    Task<bool> KeyExistsAsync(string key, Guid? ignoringId = null, CancellationToken cancellationToken = default);

    /// <summary>Paged list with optional filter / state / active flags.</summary>
    Task<List<FormDefinition>> GetPagedListAsync(
        string? filter = null,
        FormPublishState? publishState = null,
        bool? isActive = null,
        int skipCount = 0,
        int maxResultCount = 50,
        bool includeDetails = false,
        CancellationToken cancellationToken = default);

    /// <summary>Count matching the same filters as <see cref="GetPagedListAsync"/>.</summary>
    Task<long> GetPagedCountAsync(
        string? filter = null,
        FormPublishState? publishState = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
}
