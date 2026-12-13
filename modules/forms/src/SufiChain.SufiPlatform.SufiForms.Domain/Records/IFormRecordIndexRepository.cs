using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Internal repository for the <see cref="FormRecordIndex"/> projection table.
/// Used only by the Application layer for query execution; not exposed publicly.
/// </summary>
public interface IFormRecordIndexRepository : IRepository<FormRecordIndex, Guid>
{
    /// <summary>Removes all index rows for the given <paramref name="formRecordId"/>.</summary>
    Task DeleteByFormRecordIdAsync(Guid formRecordId, CancellationToken cancellationToken = default);

    /// <summary>Upserts a batch of index rows for a record in the same unit of work.</summary>
    Task UpsertAsync(IEnumerable<FormRecordIndex> rows, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns distinct form-record ids matching an equality filter on an indexable field.
    /// </summary>
    Task<List<Guid>> FindRecordIdsByFilterAsync(
        string formKey,
        string fieldName,
        string op,
        string? value,
        CancellationToken cancellationToken = default);
}
