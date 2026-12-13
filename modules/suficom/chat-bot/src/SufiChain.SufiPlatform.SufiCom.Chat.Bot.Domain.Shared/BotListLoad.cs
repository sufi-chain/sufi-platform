namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

/// <summary>
/// How the bots list treats a provider failure. Feature-off is a finished empty state.
/// Any other error must reach the grid so it can show Retry.
/// </summary>
public static class BotListLoad
{
    public static bool IsFeatureDisabled(string? errorCode) =>
        errorCode == ChatBotErrorCodes.FeatureDisabled;
}
