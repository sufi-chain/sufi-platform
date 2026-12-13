using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Controllers;

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/records/{formRecordId:guid}/tags")]
public class FormRecordTagController : SufiControllerBase
{
    private readonly IFormRecordTagAppService _service;

    public FormRecordTagController(IFormRecordTagAppService service)
    {
        _service = service;
    }

    [HttpGet]
    public virtual Task<List<TagDto>> GetTagsAsync(Guid formRecordId)
        => _service.GetTagsAsync(formRecordId);

    [HttpPut("sync")]
    public virtual Task SyncTagsAsync(Guid formRecordId, [FromBody] SyncFormRecordTagsInput input)
        => _service.SyncTagsAsync(formRecordId, input);
}

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/tags")]
public class FormRecordTagsLookupController : SufiControllerBase
{
    private readonly IFormRecordTagAppService _service;

    public FormRecordTagsLookupController(IFormRecordTagAppService service)
    {
        _service = service;
    }

    [HttpGet("search")]
    public virtual Task<List<TagDto>> SearchAsync([FromQuery] SearchFormRecordTagsInput input)
        => _service.SearchAsync(input);

    [HttpPost]
    public virtual Task<TagDto> CreateTagAsync([FromBody] CreateFormRecordTagDto input)
        => _service.CreateTagAsync(input);
}
