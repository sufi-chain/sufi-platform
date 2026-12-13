using System.Threading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;

[Authorize(AIHooshvarePermissions.Use)]
[Route("api/ai/hooshvare/runtime")]
public class HooshvareRuntimeController : SufiControllerBase, IHooshvareRuntimeAppService
{
    protected IHooshvareRuntimeAppService AppService { get; }

    public HooshvareRuntimeController(IHooshvareRuntimeAppService appService)
    {
        AppService = appService;
    }

    [HttpPost("send")]
    public virtual Task<HooshvareRuntimeResultDto> SendAsync(
        HooshvareRuntimeRequestDto input,
        CancellationToken cancellationToken = default)
    {
        return AppService.SendAsync(input, cancellationToken);
    }

    [HttpPost("agent-turn")]
    public virtual Task<HooshvareRuntimeResultDto> CompleteAgentTurnAsync(
        ChatAgentDirectTurnRequestDto input,
        CancellationToken cancellationToken = default)
    {
        return AppService.CompleteAgentTurnAsync(input, cancellationToken);
    }

#if !NETSTANDARD2_0
    [HttpPost("stream")]
    public virtual IAsyncEnumerable<HooshvareRuntimeResultDto> StreamAsync(
        HooshvareRuntimeRequestDto input,
        CancellationToken cancellationToken = default)
    {
        return AppService.StreamAsync(input, cancellationToken);
    }
#endif
}
