using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers;

public abstract class ChatController : SufiControllerBase
{
    protected ChatController()
    {
        LocalizationResource = typeof(ChatResource);
    }
}
