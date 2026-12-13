using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor;

/// <summary>
/// Base class for Chat Blazor pages and components.
/// </summary>
public abstract class ChatComponentBase : SufiComponentBase
{
    protected ChatComponentBase()
    {
        LocalizationResource = typeof(ChatPublicResource);
    }
}
