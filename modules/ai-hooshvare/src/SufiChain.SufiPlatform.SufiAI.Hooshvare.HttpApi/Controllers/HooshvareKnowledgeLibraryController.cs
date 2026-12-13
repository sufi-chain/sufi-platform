using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;

[Route("api/ai/hooshvare/{hooshvareId:guid}/knowledge-library")]
public class HooshvareKnowledgeLibraryController : SufiControllerBase, IHooshvareKnowledgeLibraryAppService
{
    protected IHooshvareKnowledgeLibraryAppService AppService { get; }

    public HooshvareKnowledgeLibraryController(IHooshvareKnowledgeLibraryAppService appService)
    {
        AppService = appService;
    }

    [HttpGet]
    public virtual Task<HooshvareKnowledgeLibraryDto> GetAsync(Guid hooshvareId)
        => AppService.GetAsync(hooshvareId);

    [HttpPost("uploads")]
    public virtual Task<HooshvareKnowledgeLibraryDto> RegisterUploadsAsync(
        Guid hooshvareId,
        RegisterHooshvareKnowledgeUploadsInput input)
        => AppService.RegisterUploadsAsync(hooshvareId, input);

    [HttpDelete("files/{fileId:guid}")]
    public virtual Task DeleteFileAsync(Guid hooshvareId, Guid fileId)
        => AppService.DeleteFileAsync(hooshvareId, fileId);

    [HttpPost("reindex")]
    public virtual Task<int> ReindexAsync(Guid hooshvareId, [FromQuery] bool forceReconvert = false)
        => AppService.ReindexAsync(hooshvareId, forceReconvert);
}
