using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Controllers;

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/records")]
public class FormRecordController : SufiControllerBase, IFormRecordAppService
{
    private readonly IFormRecordAppService _service;

    public FormRecordController(IFormRecordAppService service)
    {
        _service = service;
    }

    [HttpGet("{id:guid}")]
    public virtual Task<FormRecordDto> GetAsync(Guid id)
        => _service.GetAsync(id);

    [HttpPost("{formKey}/query")]
    public virtual Task<PagedResultDto<FormRecordDto>> QueryAsync(string formKey, [FromBody] FormQueryInput input)
        => _service.QueryAsync(formKey, input);

    [HttpPost("{formKey}")]
    public virtual Task<FormRecordDto> CreateAsync(string formKey, [FromBody] CreateUpdateFormRecordDto input)
        => _service.CreateAsync(formKey, input);

    [HttpPut("{id:guid}")]
    public virtual Task<FormRecordDto> UpdateAsync(Guid id, [FromBody] CreateUpdateFormRecordDto input)
        => _service.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public virtual Task DeleteAsync(Guid id)
        => _service.DeleteAsync(id);
}
