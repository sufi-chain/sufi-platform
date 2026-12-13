using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Controllers;

[Area(SufiFormsConsts.ModuleName)]
[RemoteService(Name = SufiFormsConsts.ModuleName)]
[Route("api/sufi-forms/public")]
[AllowAnonymous]
public class PublicFormController : SufiControllerBase, IPublicFormAppService
{
    private readonly IPublicFormAppService _service;

    public PublicFormController(IPublicFormAppService service)
    {
        _service = service;
    }

    [HttpGet("{formKey}")]
    public virtual Task<FormDefinitionDto?> GetPublishedByKeyAsync(string formKey)
        => _service.GetPublishedByKeyAsync(formKey);

    [HttpPost("{formKey}")]
    [EnableRateLimiting(FormsPublicRateLimitPolicies.Submit)]
    public virtual Task<FormRecordDto> SubmitAsync(string formKey, [FromBody] PublicFormSubmitInput input)
        => _service.SubmitAsync(formKey, input);
}
