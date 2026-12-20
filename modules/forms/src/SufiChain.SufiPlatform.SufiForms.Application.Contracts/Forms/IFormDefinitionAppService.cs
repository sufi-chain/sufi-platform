using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Application service for managing <c>FormDefinition</c> aggregates.
/// Requires <c>SufiForms.Forms</c> permissions.
/// </summary>
public interface IFormDefinitionAppService : IApplicationService
{
    Task<PagedResultDto<FormDefinitionListItemDto>> GetListAsync(GetFormDefinitionsInput input);

    Task<FormDefinitionDto> GetAsync(Guid id);

    Task<FormDefinitionDto> GetByKeyAsync(string formKey);

    Task<FormDefinitionDto> CreateAsync(CreateUpdateFormDefinitionDto input);

    Task<FormDefinitionDto> UpdateAsync(Guid id, CreateUpdateFormDefinitionDto input);

    Task DeleteAsync(Guid id);

    Task<FormDefinitionDto> PublishAsync(Guid id);

    Task<FormDefinitionDto> ArchiveAsync(Guid id);

    Task<FormDefinitionDto> UnpublishAsync(Guid id);

    Task<CreateUpdateFormDefinitionDto> ExportDefinitionAsync(Guid id);

    Task<FormDefinitionDto> ImportDefinitionAsync(CreateUpdateFormDefinitionDto input);
}
