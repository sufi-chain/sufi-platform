using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Controllers;

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/jobs")]
public class FormDataJobController : SufiControllerBase, IFormDataJobAppService
{
    private readonly IFormDataJobAppService _service;

    public FormDataJobController(IFormDataJobAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public virtual Task<PagedResultDto<FormDataJobDto>> GetListAsync([FromQuery] GetFormDataJobsInput input)
        => _service.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public virtual Task<FormDataJobDto> GetAsync(Guid id)
        => _service.GetAsync(id);

    [HttpPost("{formKey}/export")]
    public virtual Task<FormDataJobDto> EnqueueExportAsync(string formKey, [FromBody] EnqueueExportJobDto input)
        => _service.EnqueueExportAsync(formKey, input);

    [HttpPost("{formKey}/import")]
    public virtual Task<FormDataJobDto> EnqueueImportAsync(string formKey, [FromBody] EnqueueImportJobDto input)
        => _service.EnqueueImportAsync(formKey, input);

    [HttpPost("{id:guid}/cancel")]
    public virtual Task<FormDataJobDto> CancelAsync(Guid id)
        => _service.CancelAsync(id);

    [HttpGet("{id:guid}/result")]
    public virtual Task<FileContentResultDto> GetResultAsync(Guid id)
        => _service.GetResultAsync(id);
}
