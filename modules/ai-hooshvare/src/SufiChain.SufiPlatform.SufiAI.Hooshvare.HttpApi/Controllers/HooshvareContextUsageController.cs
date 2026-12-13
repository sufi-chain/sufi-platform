using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;

[Authorize(AIHooshvarePermissions.Use)]
[Route("api/ai/hooshvare/context")]
public class HooshvareContextUsageController : SufiControllerBase, IHooshvareContextUsageAppService
{
    protected IHooshvareContextUsageAppService AppService { get; }

    public HooshvareContextUsageController(IHooshvareContextUsageAppService appService)
    {
        AppService = appService;
    }

    [HttpPost("{sessionId:guid}/desk")]
    public virtual Task<HooshvareContextSessionDto> EnsureDeskSessionAsync(Guid sessionId)
    {
        return AppService.EnsureDeskSessionAsync(sessionId);
    }

    [HttpPost("desk-turns")]
    public virtual Task RecordDeskTurnAsync(RecordDeskContextTurnInput input)
    {
        return AppService.RecordDeskTurnAsync(input);
    }

    [HttpGet("{sessionId:guid}")]
    public virtual Task<HooshvareContextSessionDto?> GetSessionUsageAsync(Guid sessionId)
    {
        return AppService.GetSessionUsageAsync(sessionId);
    }

    [HttpPost("{sessionId:guid}/summarize")]
    public virtual Task<HooshvareContextSessionDto> SummarizeSessionAsync(Guid sessionId)
    {
        return AppService.SummarizeSessionAsync(sessionId);
    }

    [HttpPost("sessions")]
    public virtual Task<HooshvareContextSessionDto> StartNewSessionAsync(StartNewHooshvareContextSessionInput input)
    {
        return AppService.StartNewSessionAsync(input);
    }

    [HttpPost("{sessionId:guid}/clear")]
    public virtual Task<HooshvareContextSessionDto> ClearSessionContextAsync(Guid sessionId)
    {
        return AppService.ClearSessionContextAsync(sessionId);
    }

    [HttpGet("{sessionId:guid}/turns")]
    public virtual Task<List<HooshvareContextTurnDto>> GetTurnsAsync(Guid sessionId)
    {
        return AppService.GetTurnsAsync(sessionId);
    }
}
