using System.Threading;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;

using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Controllers;



[Authorize(AIHooshvarePermissions.Use)]

[Route("api/ai/hooshvare/user-shortcuts")]

public class HooshvareUserShortcutController : SufiControllerBase, IHooshvareUserShortcutAppService

{

    protected IHooshvareUserShortcutAppService AppService { get; }



    public HooshvareUserShortcutController(IHooshvareUserShortcutAppService appService)

    {

        AppService = appService;

    }



    [HttpGet]

    public virtual Task<HooshvareUserShortcutsDto> GetMyAsync(

        string hooshvareKey,

        CancellationToken cancellationToken = default)

    {

        return AppService.GetMyAsync(hooshvareKey, cancellationToken);

    }



    [HttpPut]

    public virtual Task<HooshvareUserShortcutsDto> ReplaceAsync(

        ReplaceHooshvareUserShortcutsInput input,

        CancellationToken cancellationToken = default)

    {

        return AppService.ReplaceAsync(input, cancellationToken);

    }



    [HttpPost("reset")]

    public virtual Task<HooshvareUserShortcutsDto> ResetAsync(

        ResetHooshvareUserShortcutsInput input,

        CancellationToken cancellationToken = default)

    {

        return AppService.ResetAsync(input, cancellationToken);

    }

}

