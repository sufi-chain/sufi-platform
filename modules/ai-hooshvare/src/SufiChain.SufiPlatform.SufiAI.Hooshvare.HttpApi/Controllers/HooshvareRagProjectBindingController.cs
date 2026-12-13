using Microsoft.AspNetCore.Mvc;

using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;



[Route("api/ai/hooshvare/{hooshvareId:guid}/rag-project-bindings")]

public class HooshvareRagProjectBindingController :

    SufiControllerBase,

    IHooshvareRagProjectBindingAppService

{

    protected IHooshvareRagProjectBindingAppService AppService { get; }



    public HooshvareRagProjectBindingController(

        IHooshvareRagProjectBindingAppService appService)

    {

        AppService = appService;

    }



    [HttpGet("~/api/ai/hooshvare/rag-project-bindings/by-project/{projectId:guid}")]

    public virtual Task<List<HooshvareRagProjectConsumerDto>> GetProjectConsumersAsync(

        Guid projectId,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase)

        => AppService.GetProjectConsumersAsync(projectId, sourceName);



    [HttpGet]

    public virtual Task<List<HooshvareRagProjectBindingDto>> GetListAsync(

        Guid hooshvareId,

        GetHooshvareRagProjectBindingsInput input)

        => AppService.GetListAsync(hooshvareId, input);



    [HttpPost]

    public virtual Task<HooshvareRagProjectBindingDto> AddAsync(

        Guid hooshvareId,

        CreateHooshvareRagProjectBindingDto input)

        => AppService.AddAsync(hooshvareId, input);



    [HttpPut("{projectId:guid}")]

    public virtual Task<HooshvareRagProjectBindingDto> SetAsync(

        Guid hooshvareId,

        Guid projectId,

        SetHooshvareRagProjectBindingInput input,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase)

        => AppService.SetAsync(hooshvareId, projectId, input, sourceName);



    [HttpDelete("{projectId:guid}")]

    public virtual Task RemoveAsync(

        Guid hooshvareId,

        Guid projectId,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase)

        => AppService.RemoveAsync(hooshvareId, projectId, sourceName);

}

