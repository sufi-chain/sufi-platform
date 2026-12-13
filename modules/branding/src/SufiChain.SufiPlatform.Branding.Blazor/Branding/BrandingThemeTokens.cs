using System.Globalization;
using System.Text;

namespace SufiChain.SufiPlatform.Branding.Blazor.Branding;

/// <summary>
/// Builds CSS custom-property overrides from a tenant/host brand color,
/// replacing all brand-driven SufiBlazor and Sufi Theme tokens at runtime.
/// </summary>
public static class BrandingThemeTokens
{
    private static readonly (int R, int G, int B) NeutralSecondaryBase = (90, 84, 106);

    /// <summary>
    /// Returns style blocks for light and dark theme roots, or null when unset.
    /// </summary>
    public static string? BuildOverrideStyles(string? brandHex)
    {
        if (!TryParseHex(brandHex, out var rgb))
        {
            return null;
        }

        var light = BuildPalette(rgb, darkMode: false);
        var dark = BuildPalette(rgb, darkMode: true);

        var css = new StringBuilder();
        AppendBlock(css, ".sb-theme-root", light);
        AppendBlock(css, ".sb-theme-root.sb-theme-dark", dark);
        return css.ToString();
    }

    private static void AppendBlock(StringBuilder css, string selector, BrandColorPalette palette)
    {
        css.AppendLine($"{selector} {{");

        // SufiBlazor — primary
        css.AppendLine($"  --sb-color-primary: {palette.Primary};");
        css.AppendLine($"  --sb-color-primary-hover: {palette.PrimaryHover};");
        css.AppendLine($"  --sb-color-primary-active: {palette.PrimaryActive};");
        css.AppendLine($"  --sb-color-primary-50: {palette.Primary50};");
        css.AppendLine($"  --sb-color-primary-100: {palette.Primary100};");
        css.AppendLine($"  --sb-color-primary-light: {palette.PrimaryLight};");
        css.AppendLine($"  --sb-color-on-primary: {palette.OnPrimary};");

        // SufiBlazor — secondary (brand-tinted neutral)
        css.AppendLine($"  --sb-color-secondary: {palette.Secondary};");
        css.AppendLine($"  --sb-color-secondary-hover: {palette.SecondaryHover};");
        css.AppendLine($"  --sb-color-secondary-active: {palette.SecondaryActive};");
        css.AppendLine($"  --sb-color-secondary-50: {palette.Secondary50};");
        css.AppendLine($"  --sb-color-secondary-100: {palette.Secondary100};");
        css.AppendLine($"  --sb-color-secondary-light: {palette.SecondaryLight};");
        css.AppendLine($"  --sb-color-on-secondary: {palette.OnSecondary};");

        // SufiBlazor — shell / page chrome
        css.AppendLine($"  --sb-color-sidebar-dark: {palette.SidebarDark};");
        css.AppendLine($"  --sb-color-page: {palette.PageGradient};");

        // SufiBlazor — aliases
        css.AppendLine($"  --sb-primary: {palette.Primary};");
        css.AppendLine($"  --sb-primary-light: {palette.PrimaryLight};");
        css.AppendLine($"  --sb-primary-dark: {palette.PrimaryHover};");
        css.AppendLine($"  --sb-primary-container: {palette.PrimaryLight};");

        // SufiBlazor — focus
        css.AppendLine($"  --sb-focus-ring-color: {palette.FocusRing};");

        // Sufi Theme — dual sidebar shell
        css.AppendLine($"  --sufi-color-rail: {palette.SufiRail};");
        css.AppendLine($"  --sufi-color-rail-hover: {palette.SufiHover};");
        css.AppendLine($"  --sufi-color-rail-active: {palette.SufiActiveTint};");
        css.AppendLine($"  --sufi-color-panel: {palette.SufiPanel};");
        css.AppendLine($"  --sufi-color-panel-border: {palette.SufiPanelBorder};");
        css.AppendLine($"  --sufi-color-panel-hover: {palette.SufiHover};");
        css.AppendLine($"  --sufi-color-panel-active: {palette.SufiActiveTint};");
        css.AppendLine($"  --sufi-color-tooltip: {palette.SufiTooltip};");
        css.AppendLine($"  --sufi-icon-rail-active: {palette.Primary};");

        css.AppendLine("}");
    }

    private static BrandColorPalette BuildPalette((int R, int G, int B) rgb, bool darkMode)
    {
        var primary = ToHex(rgb);
        var primaryHover = ToHex(Lighten(rgb, 0.1));
        var primaryActive = ToHex(Darken(rgb, 0.14));
        var primary50 = ToRgba(rgb, 0.08);
        var primary100 = darkMode
            ? ToHex(Mix(rgb, (0, 0, 0), 0.72))
            : ToHex(Lighten(rgb, 0.42));
        var primaryLight = primary100;
        var onPrimary = GetContrastText(rgb);

        var secondaryRgb = Mix(rgb, NeutralSecondaryBase, 0.62);
        var secondary = ToHex(secondaryRgb);
        var secondaryHover = ToHex(Darken(secondaryRgb, 0.08));
        var secondaryActive = ToHex(Darken(secondaryRgb, 0.16));
        var secondary50 = ToRgba(secondaryRgb, 0.08);
        var secondary100 = darkMode
            ? ToHex(Mix(secondaryRgb, (0, 0, 0), 0.55))
            : ToHex(Lighten(secondaryRgb, 0.35));
        var secondaryLight = secondary100;
        var onSecondary = GetContrastText(secondaryRgb);

        var sufiPanel = ToHex(Mix(rgb, (0, 0, 0), darkMode ? 0.88 : 0.82));
        var sufiRail = darkMode
            ? ToHex(Mix(rgb, (0, 0, 0), 0.92))
            : ToHex(Mix(rgb, (0, 0, 0), 0.78));
        var sufiTooltip = sufiPanel;
        var sidebarDark = sufiRail;
        var sufiHover = darkMode ? "rgba(255, 255, 255, 0.06)" : ToRgba(rgb, 0.06);
        var sufiActiveTint = ToRgba(rgb, 0.22);
        var sufiPanelBorder = darkMode ? "rgba(255, 255, 255, 0.08)" : ToRgba(rgb, 0.12);
        var focusRing = ToHex(Lighten(rgb, 0.18));

        var pageStart = ToHex(Mix(rgb, (106, 100, 121), darkMode ? 0.35 : 0.25));
        var pageMid = ToHex(Mix(rgb, (97, 92, 112), darkMode ? 0.4 : 0.3));
        var pageEnd = ToHex(Mix(rgb, (106, 101, 120), darkMode ? 0.35 : 0.25));
        var pageGradient =
            $"linear-gradient(180deg, {pageStart} 0%, {pageMid} 50%, {pageEnd} 100%)";

        return new BrandColorPalette(
            primary,
            primaryHover,
            primaryActive,
            primary50,
            primary100,
            primaryLight,
            onPrimary,
            secondary,
            secondaryHover,
            secondaryActive,
            secondary50,
            secondary100,
            secondaryLight,
            onSecondary,
            focusRing,
            sufiRail,
            sufiPanel,
            sufiTooltip,
            sidebarDark,
            sufiHover,
            sufiActiveTint,
            sufiPanelBorder,
            pageGradient);
    }

    private static string GetContrastText((int R, int G, int B) rgb)
    {
        var luminance = (0.299 * rgb.R + 0.587 * rgb.G + 0.114 * rgb.B) / 255d;
        return luminance > 0.62 ? "#0f172a" : "#FCFCFC";
    }

    private static bool TryParseHex(string? value, out (int R, int G, int B) rgb)
    {
        rgb = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var hex = value.Trim();
        if (hex.StartsWith('#'))
        {
            hex = hex[1..];
        }

        if (hex.Length == 3)
        {
            hex = string.Concat(hex.Select(c => $"{c}{c}"));
        }

        if (hex.Length < 6)
        {
            return false;
        }

        hex = hex[..6];
        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var parsed))
        {
            return false;
        }

        rgb = ((parsed >> 16) & 0xFF, (parsed >> 8) & 0xFF, parsed & 0xFF);
        return true;
    }

    private static (int R, int G, int B) Lighten((int R, int G, int B) rgb, double amount) =>
        Mix(rgb, (255, 255, 255), amount);

    private static (int R, int G, int B) Darken((int R, int G, int B) rgb, double amount) =>
        Mix(rgb, (0, 0, 0), amount);

    private static (int R, int G, int B) Mix((int R, int G, int B) a, (int R, int G, int B) b, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return (
            (int)Math.Round(a.R + (b.R - a.R) * amount),
            (int)Math.Round(a.G + (b.G - a.G) * amount),
            (int)Math.Round(a.B + (b.B - a.B) * amount));
    }

    private static string ToHex((int R, int G, int B) rgb) =>
        $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";

    private static string ToRgba((int R, int G, int B) rgb, double alpha) =>
        $"rgba({rgb.R}, {rgb.G}, {rgb.B}, {alpha.ToString(CultureInfo.InvariantCulture)})";

    private sealed record BrandColorPalette(
        string Primary,
        string PrimaryHover,
        string PrimaryActive,
        string Primary50,
        string Primary100,
        string PrimaryLight,
        string OnPrimary,
        string Secondary,
        string SecondaryHover,
        string SecondaryActive,
        string Secondary50,
        string Secondary100,
        string SecondaryLight,
        string OnSecondary,
        string FocusRing,
        string SufiRail,
        string SufiPanel,
        string SufiTooltip,
        string SidebarDark,
        string SufiHover,
        string SufiActiveTint,
        string SufiPanelBorder,
        string PageGradient);
}
