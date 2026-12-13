using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Repository contract for <see cref="FormRecord"/> aggregates.
/// </summary>
public interface IFormRecordRepository : IRepository<FormRecord, Guid>
{
    /// <summary>Returns records for a given form; paging applied by caller.</summary>
    Task<List<FormRecord>> GetListByFormKeyAsync(
        string formKey,
        int skipCount = 0,
        int maxResultCount = 50,
        string? sorting = null,
        CancellationToken cancellationToken = default);

    Task<long> GetCountByFormKeyAsync(string formKey, CancellationToken cancellationToken = default);

    /// <summary>Returns records linked to a specific external reference.</summary>
    Task<List<FormRecord>> GetByExternalReferenceAsync(
        string formKey,
        string externalReference,
        CancellationToken cancellationToken = default);

    /// <summary>Returns records linked to a workflow instance.</summary>
    Task<List<FormRecord>> GetByWorkflowInstanceAsync(
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default);
}
