using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.HelpDesk.Ai;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/rag-projects")]
public class HelpDeskRagProjectCatalogIntegrationController :
    SufiControllerBase,
    IHelpDeskRagProjectCatalogIntegrationService
{
    private readonly IHelpDeskRagProjectCatalogIntegrationService _service;

    public HelpDeskRagProjectCatalogIntegrationController(
        IHelpDeskRagProjectCatalogIntegrationService service)
    {
        _service = service;
    }

    [HttpGet]
    public virtual Task<List<HelpDeskRagProjectDto>> GetProjectsAsync(
        Guid hooshvareId,
        string sourceName = HelpDeskRagSourceNames.KnowledgeBase)
    {
        return _service.GetProjectsAsync(hooshvareId, sourceName);
    }

    [HttpGet("catalog")]
    public virtual Task<List<HelpDeskRagProjectDto>> GetCatalogAsync(
        string sourceName = HelpDeskRagSourceNames.KnowledgeBase)
    {
        return _service.GetCatalogAsync(sourceName);
    }

    [HttpPost("validate")]
    public virtual Task<ValidateHelpDeskRagProjectsResultDto> ValidateAsync(
        Guid hooshvareId,
        List<Guid> projectIds,
        string sourceName = HelpDeskRagSourceNames.KnowledgeBase)
    {
        return _service.ValidateAsync(hooshvareId, projectIds, sourceName);
    }
}
