using System;
using System.Collections;
using System.Linq;
using Volo.Abp.ExceptionHandling;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Pure rules for a CMS Hooshvare turn, kept here so they can be unit tested without the Blazor host.
/// </summary>
public static class CmsHooshvareTurnPolicy
{
    /// <summary>
    /// The model route id to send with a turn. When the Hooshvare does not allow user model selection the
    /// server rejects any explicit id (ModelRouteNotAllowedForHooshvare), so none is sent and the route default
    /// is used. See #340.
    /// </summary>
    public static Guid? ModelConfigurationIdToSend(bool allowUserModelSelection, Guid? requestedModelConfigurationId)
    {
        return allowUserModelSelection ? requestedModelConfigurationId : null;
    }

    public const string ProviderAuthorizationFailed = "AI:ProviderAuthorizationFailed";

    public const string ProviderRateLimited = "AI:ProviderRateLimited";

    public const string ProviderUnavailable = "AI:ProviderUnavailable";

    public const string ProviderRequestFailed = "AI:ProviderRequestFailed";

    /// <summary>
    /// The provider-status code to show instead of the generic reply failure, when the turn already carries one.
    /// </summary>
    public static string? ProviderFailureCode(Exception? exception)
    {
        if (!TryDescribeBusinessError(exception, out var code, out _) || string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        return code is ProviderAuthorizationFailed or ProviderRateLimited or ProviderUnavailable
            ? code
            : null;
    }

    /// <summary>
    /// Localized text for a failed CMS Writer or SEO turn. A missing translation keeps the caller's fallback.
    /// </summary>
    public static string TurnFailureText(Exception? exception, Func<string, string> localize, string fallbackKey)
    {
        if (!TryDescribeBusinessError(exception, out var code, out _) || string.IsNullOrWhiteSpace(code))
        {
            return localize(fallbackKey);
        }

        if (code == ProviderRequestFailed)
        {
            var template = localize(code);
            if (string.IsNullOrWhiteSpace(template) || string.Equals(template, code, StringComparison.Ordinal))
            {
                return localize(fallbackKey);
            }

            return FormatStatus(template, ReadStatusCode(exception));
        }

        if (code is not (ProviderAuthorizationFailed or ProviderRateLimited or ProviderUnavailable))
        {
            return localize(fallbackKey);
        }

        var text = localize(code);
        if (string.IsNullOrWhiteSpace(text) || string.Equals(text, code, StringComparison.Ordinal))
        {
            return localize(fallbackKey);
        }

        return text;
    }

    private static string FormatStatus(string template, int? statusCode)
    {
        if (!template.Contains("{StatusCode}", StringComparison.Ordinal))
        {
            return template;
        }

        if (statusCode is int code)
        {
            return template.Replace("{StatusCode}", code.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        return template
            .Replace(" (HTTP {StatusCode})", string.Empty, StringComparison.Ordinal)
            .Replace("(HTTP {StatusCode})", string.Empty, StringComparison.Ordinal)
            .Replace("{StatusCode}", string.Empty, StringComparison.Ordinal);
    }

    private static int? ReadStatusCode(Exception? exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current.Data["StatusCode"] is int status)
            {
                return status;
            }

            if (current.Data["StatusCode"] is string text
                && int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the business error code and data on <paramref name="exception"/> or one of its inner exceptions,
    /// so a failed turn logs why it failed instead of only the generic exception message.
    /// </summary>
    public static bool TryDescribeBusinessError(Exception? exception, out string? code, out string data)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is IHasErrorCode hasCode)
            {
                code = hasCode.Code;
                data = FormatData(current.Data);
                return true;
            }
        }

        code = null;
        data = string.Empty;
        return false;
    }

    private static string FormatData(IDictionary? data)
    {
        if (data == null || data.Count == 0)
        {
            return string.Empty;
        }

        return string.Join(", ", data.Cast<DictionaryEntry>()
            .OrderBy(entry => entry.Key?.ToString(), StringComparer.Ordinal)
            .Select(entry => $"{entry.Key}={entry.Value}"));
    }
}
