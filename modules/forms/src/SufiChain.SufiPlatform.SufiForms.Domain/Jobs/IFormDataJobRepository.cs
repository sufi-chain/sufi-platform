using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

/// <summary>
/// Repository contract for <see cref="FormDataJob"/> aggregates.
/// </summary>
public interface IFormDataJobRepository : IRepository<FormDataJob, Guid>
{
    Task<List<FormDataJob>> GetListByFormKeyAsync(
        string formKey,
        FormDataJobStatus? status = null,
        int skipCount = 0,
        int maxResultCount = 20,
        CancellationToken cancellationToken = default);

    Task<List<FormDataJob>> GetListByRequesterAsync(
        Guid requestedByUserId,
        int skipCount = 0,
        int maxResultCount = 20,
        CancellationToken cancellationToken = default);

    Task<bool> HasRunningJobAsync(Guid formDefinitionId, FormDataJobType jobType, CancellationToken cancellationToken = default);
}
