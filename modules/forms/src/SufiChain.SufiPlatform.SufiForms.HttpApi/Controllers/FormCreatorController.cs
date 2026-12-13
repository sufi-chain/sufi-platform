using Microsoft.AspNetCore.Mvc;

using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

using SufiChain.SufiPlatform.SufiForms.Hooshvare;

using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

using Volo.Abp;



namespace SufiChain.SufiPlatform.SufiForms.Controllers;



[Area(SufiFormsConsts.ModuleName)]

[RemoteService(Name = SufiFormsConsts.ModuleName)]

[Route("api/sufi-forms/creator")]

public class FormCreatorController : SufiControllerBase, IFormCreatorAppService

{

    private readonly IFormCreatorAppService _service;

    public FormCreatorController(IFormCreatorAppService service) => _service = service;



    [HttpPost("composer-session")]

    public virtual Task<Guid> CreateComposerSessionAsync() => _service.CreateComposerSessionAsync();



    [HttpPost("conversation")]

    public virtual Task<FormCreatorReplyDto> ConverseAsync([FromBody] FormCreatorConversationInput input)

        => _service.ConverseAsync(input);



    [HttpPost("build")]

    public virtual Task<FormDefinitionDto> BuildAsync([FromBody] FormCreatorBuildInput input)

        => _service.BuildAsync(input);

}

