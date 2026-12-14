using System.Globalization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor;

public abstract class ChatBotComponentBase : SufiComponentBase
{
    protected ChatBotComponentBase()
    {
        LocalizationResource = typeof(ChatBotResource);
    }

    protected string LayoutDir => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? "rtl" : "ltr";
}
