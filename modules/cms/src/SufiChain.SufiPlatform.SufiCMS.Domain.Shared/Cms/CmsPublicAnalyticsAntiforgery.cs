using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics;

/// <summary>
/// Names for the public analytics beacon's antiforgery header.
/// The capture endpoint stays validated. The page supplies the token and the script sends it.
/// </summary>
public static class CmsPublicAnalyticsAntiforgery
{
    public const string HeaderName = "RequestVerificationToken";

    public const string ScriptAttributeName = "data-request-verification-token";

    public static void ApplyScriptAttribute(IDictionary<string, string?> attributes, string? requestToken)
    {
        if (string.IsNullOrWhiteSpace(requestToken))
        {
            return;
        }

        attributes[ScriptAttributeName] = requestToken;
    }
}
