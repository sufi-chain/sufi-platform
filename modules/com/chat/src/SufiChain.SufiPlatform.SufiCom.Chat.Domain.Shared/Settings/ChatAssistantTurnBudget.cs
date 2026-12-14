using System.Globalization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

/// <summary>
/// Total cap for one assistant turn. Zero means no cap: the turn ends when the user
/// stops it, the session closes, or the host shuts down (sufi-chain#551).
/// A positive <c>ChatOptions.AssistantTurnTimeoutSeconds</c> wins over the setting.
/// </summary>
public static class ChatAssistantTurnBudget
{
    public const int MaxSeconds = 86_400;

    public static int Resolve(int optionSeconds, string? settingRaw)
    {
        if (optionSeconds > 0)
        {
            return optionSeconds > MaxSeconds ? MaxSeconds : optionSeconds;
        }

        return FromSetting(settingRaw);
    }

    public static int FromSetting(string? raw)
    {
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) || seconds <= 0)
        {
            return 0;
        }

        return seconds > MaxSeconds ? MaxSeconds : seconds;
    }
}
