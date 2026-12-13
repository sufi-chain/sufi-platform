using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Holds large <c>data:</c> URIs out of HTML parsers and regular expressions.
/// A single-file section often inlines a base64 image. AngleSharp and the page sanitizer
/// scan that text. Replacing it with a short token keeps the parse on the markup.
/// </summary>
public static class CmsInlineDataUris
{
    /// <summary>Data URIs shorter than this stay in the markup. Small icons are not the timeout.</summary>
    public const int MinimumShieldLength = 1024;

    public static CmsInlineDataUriShield Shield(string? html)
    {
        if (string.IsNullOrEmpty(html) || html.IndexOf("data:", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return CmsInlineDataUriShield.None(html ?? string.Empty);
        }

        var shield = CmsInlineDataUriShield.Create(html.Length);
        var builder = new StringBuilder(html.Length);
        var index = 0;
        while (index < html.Length)
        {
            var start = IndexOfData(html, index);
            if (start < 0)
            {
                builder.Append(html, index, html.Length - index);
                break;
            }

            var end = EndOfDataUri(html, start);
            if (end - start < MinimumShieldLength)
            {
                var step = Math.Min(5, html.Length - start);
                builder.Append(html, index, start - index + step);
                index = start + step;
                continue;
            }

            builder.Append(html, index, start - index);
            builder.Append(shield.Add(html.Substring(start, end - start)));
            index = end;
        }

        shield.Html = shield.Count == 0 ? html : builder.ToString();
        return shield;
    }

    private static int IndexOfData(string html, int start)
    {
        for (var i = start; i <= html.Length - 5; i++)
        {
            if ((html[i] == 'd' || html[i] == 'D')
                && html.AsSpan(i, 5).Equals("data:", StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static int EndOfDataUri(string html, int start)
    {
        var window = Math.Min(120, html.Length - start);
        if (window <= 0)
        {
            return start;
        }

        var headerEnd = html.IndexOf(";base64,", start, window, StringComparison.OrdinalIgnoreCase);
        if (headerEnd < 0)
        {
            return start;
        }

        var index = headerEnd + ";base64,".Length;
        while (index < html.Length && IsBase64Char(html[index]))
        {
            index++;
        }

        return index;
    }

    private static bool IsBase64Char(char value) =>
        value is >= 'A' and <= 'Z'
            or >= 'a' and <= 'z'
            or >= '0' and <= '9'
            or '+' or '/' or '='
            or '\r' or '\n' or '\t' or ' ';
}

public sealed class CmsInlineDataUriShield
{
    private readonly List<string> _values = new();

    private CmsInlineDataUriShield(string? tokenPrefix)
    {
        TokenPrefix = tokenPrefix;
    }

    public string Html { get; set; } = string.Empty;

    public string? TokenPrefix { get; }

    public int Count => _values.Count;

    public static CmsInlineDataUriShield None(string html) => new(null) { Html = html };

    public static CmsInlineDataUriShield Create(int capacityHint)
    {
        _ = capacityHint;
        return new CmsInlineDataUriShield(CmsInlineDataUrisToken.NewPrefix());
    }

    public string Add(string value)
    {
        if (TokenPrefix == null)
        {
            throw new InvalidOperationException("This shield does not store data URIs.");
        }

        var token = Token(_values.Count);
        _values.Add(value);
        return token;
    }

    public string Token(int index)
    {
        if (TokenPrefix == null)
        {
            throw new InvalidOperationException("This shield does not store data URIs.");
        }

        return TokenPrefix + index.ToString(CultureInfo.InvariantCulture) + "/";
    }

    public string Restore(string? html)
    {
        if (string.IsNullOrEmpty(html) || TokenPrefix == null || _values.Count == 0)
        {
            return html ?? string.Empty;
        }

        var result = html;
        for (var i = _values.Count - 1; i >= 0; i--)
        {
            result = result.Replace(Token(i), _values[i], StringComparison.Ordinal);
        }

        return result;
    }

    public string ValueAt(int index) => _values[index];
}

internal static class CmsInlineDataUrisToken
{
    public static string NewPrefix() => "https://cms.invalid/inline/" + Guid.NewGuid().ToString("N").Substring(0, 8) + "/";
}
