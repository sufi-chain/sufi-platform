using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

/// <summary>
/// Integration service for creating and querying form records from other modules.
/// </summary>
[IntegrationService]
public interface IFormRecordIntegrationService : IApplicationService
{
    Task<FormRecordDto?> FindAsync(Guid id);

    /// <summary>Creates a record on behalf of the calling module.</summary>
    Task<FormRecordDto> CreateAsync(string formKey, CreateUpdateFormRecordDto input);

    /// <summary>Queries records by external reference (module-specific correlation id).</summary>
    Task<List<FormRecordDto>> GetByExternalReferenceAsync(string formKey, string externalReference);

    /// <summary>
    /// Creates a record for the external reference, or replaces the values of the latest one.
    /// </summary>
    Task<FormRecordDto> UpsertByExternalReferenceAsync(string formKey, CreateUpdateFormRecordDto input);

    /// <summary>Queries records linked to a workflow instance.</summary>
    Task<List<FormRecordDto>> GetByWorkflowInstanceAsync(Guid workflowInstanceId);
}
