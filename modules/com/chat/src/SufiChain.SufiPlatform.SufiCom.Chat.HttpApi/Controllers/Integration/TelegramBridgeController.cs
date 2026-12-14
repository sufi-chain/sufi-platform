using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers.Integration;

/// <summary>
/// M2M HTTP surface for the ForeignHost Telegram runtime. The ForeignHost POSTs inbound
/// Telegram user-account messages and auth-state transitions here. Exposed anonymously
/// (the underlying <see cref="ITelegramBridgeIntegrationService"/> is an
/// <c>[IntegrationService]</c>); tenant context is resolved from the referenced connection.
/// </summary>
[RemoteService(Name = ChatRemoteServiceConsts.RemoteServiceName)]
[Area(ChatRemoteServiceConsts.ModuleName)]
[ControllerName("TelegramBridge")]
[TelegramBridgeHmac]
[Route("integration-api/telegram-bridge")]
public class TelegramBridgeController : SufiControllerBase, ITelegramBridgeIntegrationService
{
    protected ITelegramBridgeIntegrationService BridgeService { get; }

    public TelegramBridgeController(ITelegramBridgeIntegrationService bridgeService)
    {
        BridgeService = bridgeService;
    }

    [HttpPost]
    [Route("ingest")]
    public virtual Task<IngestTelegramBridgeResult> IngestAsync([FromBody] IngestTelegramBridgeInput input)
    {
        return BridgeService.IngestAsync(input);
    }

    [HttpPost]
    [Route("status")]
    public virtual Task UpdateStatusAsync([FromBody] UpdateTelegramBridgeStatusInput input)
    {
        return BridgeService.UpdateStatusAsync(input);
    }
}
