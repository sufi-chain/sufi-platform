using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public abstract class ChatBotAppService : SufiApplicationService
{
    protected ChatBotAppService()
    {
        LocalizationResource = typeof(ChatBotResource);
    }

    protected virtual async Task CheckEnabledAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(ChatBotFeatures.Enable))
        {
            throw new BusinessException(ChatBotErrorCodes.FeatureDisabled);
        }
    }
}
