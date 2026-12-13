using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Application service for form record CRUD and schema-driven queries.
/// </summary>
public interface IFormRecordAppService : IApplicationService
{
    Task<FormRecordDto> GetAsync(Guid id);

    /// <summary>
    /// Schema-driven query for a specific form.  Filters and sort must target indexable fields only.
    /// </summary>
    Task<PagedResultDto<FormRecordDto>> QueryAsync(string formKey, FormQueryInput input);

    Task<FormRecordDto> CreateAsync(string formKey, CreateUpdateFormRecordDto input);

    Task<FormRecordDto> UpdateAsync(Guid id, CreateUpdateFormRecordDto input);

    Task DeleteAsync(Guid id);
}
