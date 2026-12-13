using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiForms.Hooshvare;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Controllers;

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/record-hooshvare")]
public class FormRecordHooshvareController : SufiControllerBase, IFormRecordHooshvareAppService
{
    private readonly IFormRecordHooshvareAppService _service;
    public FormRecordHooshvareController(IFormRecordHooshvareAppService service) => _service = service;

    [HttpPost("session")]
    public virtual Task<Guid> CreateSessionAsync(FormRecordHooshvareSessionInput input) => _service.CreateSessionAsync(input);

    [HttpPost("send")]
    public virtual Task<FormRecordHooshvareReplyDto> SendAsync(FormRecordHooshvareInput input) => _service.SendAsync(input);
}
