using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Picks the localization key for a failed assistant turn. Provider failures keep their
/// existing AI resource key so the bubble can show that text in every culture.
/// </summary>
public static class ChatTurnFailureText
{
    public static string LocalizationKey(Exception? exception, bool isAvailability = false, bool isAccessDenied = false)
    {
        if (exception is BusinessException business && IsProviderFailure(business.Code))
        {
            return business.Code == AIHooshvareErrorCodes.McpProviderResponseInvalid
                ? "Chat:AiProviderFailed"
                : business.Code!;
        }

        if (isAccessDenied)
        {
            return ChatErrorCodes.InboxAssistantAccessDenied;
        }

        if (isAvailability)
        {
            return "Chat:AiUnavailable";
        }

        return "Chat:AiReplyFailed";
    }

    public static bool IsProviderFailure(string? code) =>
        code is AIErrorCodes.ProviderAuthorizationFailed
            or AIErrorCodes.ProviderRateLimited
            or AIErrorCodes.ProviderUnavailable
            or AIErrorCodes.ProviderRequestFailed
            or AIErrorCodes.ProviderRequestFailedBrief
            or AIHooshvareErrorCodes.McpProviderResponseInvalid;
}
