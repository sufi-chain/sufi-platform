namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Shows a localized failure from the stored code. Unknown codes keep the English text already on the row.
/// </summary>
public static class MessageLogFailureText
{
    public const string FeatureDisabled = "FeatureDisabled";
    public const string NoRecipients = "NoRecipients";
    public const string ProviderRequestFailed = "ProviderRequestFailed";

    public static string? KeyFor(string? failureCode) => failureCode switch
    {
        FeatureDisabled => "MessageLogs:Failure:FeatureDisabled",
        NoRecipients => "MessageLogs:Failure:NoRecipients",
        ProviderRequestFailed => "MessageLogs:Failure:ProviderRequestFailed",
        _ => null
    };

    public static string Display(string? failureCode, string? storedReason, Func<string, string?> localize)
    {
        var key = KeyFor(failureCode);
        if (key == null)
        {
            return storedReason ?? string.Empty;
        }

        var localized = localize(key);
        if (string.IsNullOrWhiteSpace(localized) || string.Equals(localized, key, StringComparison.Ordinal))
        {
            return storedReason ?? string.Empty;
        }

        return localized;
    }
}
