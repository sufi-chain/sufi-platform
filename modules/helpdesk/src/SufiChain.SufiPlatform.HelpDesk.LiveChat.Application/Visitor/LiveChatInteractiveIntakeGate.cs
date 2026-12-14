using SufiChain.SufiPlatform.HelpDesk.LiveChat;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

/// <summary>
/// Decides when the language step and the SufiForms intake actually run.
/// The feature flag defaults off. An inbox with no settings stays as it is today.
/// </summary>
public static class LiveChatInteractiveIntakeGate
{
    public static readonly string[] VisitorPickerLanguages = LiveChatConsts.VisitorPickerLanguages;

    public static bool HasConfiguration(LiveChatInboxPolicy inbox)
    {
        return inbox.LanguageStepEnabled || IsFormSet(inbox.IntakeFormDefinitionId);
    }

    public static bool LanguageStepActive(bool featureEnabled, LiveChatInboxPolicy inbox)
    {
        return featureEnabled &&
               inbox.LanguageStepEnabled &&
               inbox.OfferedLanguages.Count > 0;
    }

    public static bool IntakeActive(bool featureEnabled, LiveChatInboxPolicy inbox)
    {
        return featureEnabled && IsFormSet(inbox.IntakeFormDefinitionId);
    }

    public static string? MatchOfferedLanguage(IReadOnlyList<string> offered, string? culture)
    {
        var normalized = LiveChatSessionProfile.NormalizeCulture(culture);
        if (normalized == null)
        {
            return null;
        }

        foreach (var item in offered)
        {
            var candidate = LiveChatSessionProfile.NormalizeCulture(item);
            if (string.Equals(candidate, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Persian and English first, Arabic next, then any other code the inbox stored.
    /// </summary>
    public static List<string> OrderLanguages(IEnumerable<string>? offered)
    {
        var codes = (offered ?? Array.Empty<string>())
            .Select(LiveChatSessionProfile.NormalizeCulture)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        string Rank(string code) => code switch
        {
            "fa" => "0",
            "en" => "1",
            "ar" => "2",
            _ => "3" + code
        };

        codes.Sort((left, right) => string.Compare(Rank(left), Rank(right), StringComparison.Ordinal));
        return codes;
    }

    private static bool IsFormSet(Guid? formDefinitionId) =>
        formDefinitionId is Guid id && id != Guid.Empty;
}
