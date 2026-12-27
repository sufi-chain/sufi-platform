using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Controllers;

/// <summary>
/// Base for LiveChat API controllers. Sets the localization resource so error messages
/// resolve against <see cref="LiveChatResource"/>.
/// </summary>
public abstract class LiveChatController : SufiControllerBase
{
    protected LiveChatController()
    {
        LocalizationResource = typeof(LiveChatResource);
    }
}
