using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Controllers;

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/forms")]
public class FormDefinitionController : SufiControllerBase, IFormDefinitionAppService
{
    private readonly IFormDefinitionAppService _service;

    public FormDefinitionController(IFormDefinitionAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public virtual Task<PagedResultDto<FormDefinitionListItemDto>> GetListAsync(GetFormDefinitionsInput input)
        => _service.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public virtual Task<FormDefinitionDto> GetAsync(Guid id)
        => _service.GetAsync(id);

    [HttpGet("by-key/{formKey}")]
    public virtual Task<FormDefinitionDto> GetByKeyAsync(string formKey)
        => _service.GetByKeyAsync(formKey);

    [HttpPost]
    public virtual Task<FormDefinitionDto> CreateAsync([FromBody] CreateUpdateFormDefinitionDto input)
        => _service.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public virtual Task<FormDefinitionDto> UpdateAsync(Guid id, [FromBody] CreateUpdateFormDefinitionDto input)
        => _service.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public virtual Task DeleteAsync(Guid id)
        => _service.DeleteAsync(id);

    [HttpPost("{id:guid}/publish")]
    public virtual Task<FormDefinitionDto> PublishAsync(Guid id)
        => _service.PublishAsync(id);

    [HttpPost("{id:guid}/archive")]
    public virtual Task<FormDefinitionDto> ArchiveAsync(Guid id)
        => _service.ArchiveAsync(id);

    [HttpPost("{id:guid}/unpublish")]
    public virtual Task<FormDefinitionDto> UnpublishAsync(Guid id)
        => _service.UnpublishAsync(id);

    [HttpGet("{id:guid}/export")]
    public virtual Task<CreateUpdateFormDefinitionDto> ExportDefinitionAsync(Guid id)
        => _service.ExportDefinitionAsync(id);

    [HttpPost("import")]
    public virtual Task<FormDefinitionDto> ImportDefinitionAsync([FromBody] CreateUpdateFormDefinitionDto input)
        => _service.ImportDefinitionAsync(input);
}
