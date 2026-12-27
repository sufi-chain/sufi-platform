using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// Builds the hidden opening/resume instruction sent to VisitorSupport.
/// The visitor never sees this text; only the LLM reply is posted to the transcript.
/// </summary>
public static class LiveChatAiOpeningPrompt
{
    public static string Build(
        IStringLocalizer<LiveChatResource> localizer,
        string? metadataJson,
        bool resumeFromOperator)
    {
        var identity = FormatVisitorIdentity(HooshvareRequestContextMetadata.TryParseContext(metadataJson));
        var key = resumeFromOperator ? "LiveChat:AiOpeningResume" : "LiveChat:AiOpeningStart";
        return string.Format(localizer[key].Value, identity);
    }

    public static string FormatVisitorIdentity(IReadOnlyDictionary<string, string> context)
    {
        var parts = new List<string>();
        Add(parts, "firstName", LiveChatHooshvareInvitationContextHelper.FirstNameKey, context);
        Add(parts, "surname", LiveChatHooshvareInvitationContextHelper.SurnameKey, context);
        Add(parts, "phoneNumber", LiveChatHooshvareInvitationContextHelper.PhoneNumberKey, context);
        Add(parts, "contactName", LiveChatHooshvareInvitationContextHelper.ContactNameKey, context);
        Add(parts, "visitorLanguage", LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey, context);
        Add(parts, "intakeAnswers", LiveChatHooshvareInvitationContextHelper.IntakeAnswersKey, context);
        return parts.Count == 0 ? "(not provided)" : string.Join("; ", parts);
    }

    private static void Add(
        List<string> parts,
        string label,
        string key,
        IReadOnlyDictionary<string, string> context)
    {
        if (context.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            parts.Add($"{label}={value.Trim()}");
        }
    }
}
