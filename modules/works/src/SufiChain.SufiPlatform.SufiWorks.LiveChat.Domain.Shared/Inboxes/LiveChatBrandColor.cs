using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Colours carried into the visitor chat frame.
/// Only hex and rgb/rgba pass, so a stored or query value cannot inject CSS.
/// </summary>
public static class LiveChatBrandColor
{
    public const double MinimumTextContrast = 4.5;

    private static readonly Regex HexColor = new("^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$", RegexOptions.CultureInvariant);

    private static readonly Regex RgbColor = new(
        @"^(rgb|rgba)\(\s*(\d{1,3})\s*,\s*(\d{1,3})\s*,\s*(\d{1,3})\s*(?:,\s*(\d*\.?\d+)\s*)?\)$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>Hex or rgb/rgba, or null when the value is not a colour.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (HexColor.IsMatch(trimmed))
        {
            return trimmed.ToLowerInvariant();
        }

        var match = RgbColor.Match(trimmed);
        if (!match.Success)
        {
            return null;
        }

        var function = match.Groups[1].Value;
        var isRgba = function.Equals("rgba", StringComparison.OrdinalIgnoreCase);
        if (!int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var red) ||
            !int.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var green) ||
            !int.TryParse(match.Groups[4].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var blue) ||
            red > 255 || green > 255 || blue > 255)
        {
            return null;
        }

        var alphaGroup = match.Groups[5];
        if (isRgba != alphaGroup.Success)
        {
            return null;
        }

        if (!isRgba)
        {
            return FormattableString.Invariant($"rgb({red}, {green}, {blue})");
        }

        if (!double.TryParse(alphaGroup.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var alpha) ||
            alpha < 0 || alpha > 1)
        {
            return null;
        }

        var alphaText = alpha.ToString("0.##", CultureInfo.InvariantCulture);
        return FormattableString.Invariant($"rgba({red}, {green}, {blue}, {alphaText})");
    }

    /// <summary>
    /// Inline style for the visitor shell root: <c>--lc-brand</c> and <c>--lc-brand-text</c>.
    /// Null when no valid brand colour is set (the theme primary applies).
    /// </summary>
    public static string? BuildCssVariables(string? primaryColor, string? textColor)
    {
        var primary = Normalize(primaryColor);
        if (primary is null)
        {
            return null;
        }

        var text = ContrastText(primary, Normalize(textColor));
        return $"--lc-brand: {primary}; --lc-brand-text: {text};";
    }

    /// <summary>
    /// Embed palette wins over the inbox brand. Unset colours are omitted so the theme stays as it is today.
    /// </summary>
    public static string? BuildCssVariables(LiveChatEmbedPalette? palette, string? inboxPrimary, string? inboxText)
    {
        var embedPrimary = palette?.Primary;
        var primary = embedPrimary ?? Normalize(inboxPrimary);
        var givenText = embedPrimary != null
            ? palette?.Text
            : palette?.Text ?? Normalize(inboxText);
        var accent = palette?.Accent;
        var background = palette?.Background;
        var surface = palette?.Surface;

        if (primary is null && accent is null && background is null && surface is null)
        {
            return null;
        }

        var parts = new List<string>();
        if (primary != null)
        {
            parts.Add($"--lc-brand: {primary}");
            parts.Add($"--lc-brand-text: {ContrastText(primary, givenText)}");
        }

        if (accent != null)
        {
            parts.Add($"--lc-accent: {accent}");
        }

        if (background != null)
        {
            parts.Add($"--lc-bg: {background}");
        }

        if (surface != null)
        {
            parts.Add($"--lc-surface: {surface}");
            parts.Add($"--lc-surface-muted: color-mix(in srgb, {surface} 72%, transparent)");
        }

        return string.Join("; ", parts) + ";";
    }

    /// <summary>White or black, whichever contrasts more with <paramref name="primary"/>. A given colour is kept only at 4.5:1 or better.</summary>
    public static string ContrastText(string primary, string? textColor)
    {
        var background = ToRgb(primary);
        if (background is null)
        {
            return "#ffffff";
        }

        if (textColor != null && ToRgb(textColor) is { } given && Contrast(background.Value, given) >= MinimumTextContrast)
        {
            return textColor;
        }

        var white = Contrast(background.Value, (255, 255, 255));
        var black = Contrast(background.Value, (0, 0, 0));
        return white >= black ? "#ffffff" : "#000000";
    }

    private static (int R, int G, int B)? ToRgb(string color)
    {
        var normalized = Normalize(color);
        if (normalized is null)
        {
            return null;
        }

        if (normalized.StartsWith('#'))
        {
            var hex = normalized.Length == 4
                ? new string(new[] { normalized[1], normalized[1], normalized[2], normalized[2], normalized[3], normalized[3] })
                : normalized[1..];
            if (hex.Length < 6)
            {
                return null;
            }

            return (
                int.Parse(hex[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }

        var match = RgbColor.Match(normalized);
        if (!match.Success)
        {
            return null;
        }

        return (int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
            int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture),
            int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture));
    }

    private static double Contrast((int R, int G, int B) a, (int R, int G, int B) b)
    {
        var lighter = Math.Max(Luminance(a), Luminance(b));
        var darker = Math.Min(Luminance(a), Luminance(b));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance((int R, int G, int B) color)
    {
        static double Channel(int value)
        {
            var channel = value / 255d;
            return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }
}

/// <summary>Sanitized colours from the embed query. Null members were absent or rejected.</summary>
public sealed class LiveChatEmbedPalette
{
    public string? Primary { get; init; }

    public string? Text { get; init; }

    public string? Accent { get; init; }

    public string? Background { get; init; }

    public string? Surface { get; init; }
}
