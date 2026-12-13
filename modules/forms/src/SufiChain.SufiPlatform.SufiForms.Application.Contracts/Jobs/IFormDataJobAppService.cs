using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

public interface IFormDataJobAppService : IApplicationService
{
    Task<PagedResultDto<FormDataJobDto>> GetListAsync(GetFormDataJobsInput input);

    Task<FormDataJobDto> GetAsync(Guid id);

    /// <summary>Enqueues an export job for the specified form. Requires <c>Records.Export</c> permission.</summary>
    Task<FormDataJobDto> EnqueueExportAsync(string formKey, EnqueueExportJobDto input);

    /// <summary>Enqueues an import job for the specified form. Requires <c>Records.Import</c> permission.</summary>
    Task<FormDataJobDto> EnqueueImportAsync(string formKey, EnqueueImportJobDto input);

    /// <summary>Cancels a pending job.</summary>
    Task<FormDataJobDto> CancelAsync(Guid id);

    /// <summary>Downloads the export CSV or the import error report stored for a finished job.</summary>
    Task<FileContentResultDto> GetResultAsync(Guid id);
}
