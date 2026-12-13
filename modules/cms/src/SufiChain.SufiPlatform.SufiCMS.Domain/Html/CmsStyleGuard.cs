using System.Text.Json;
using System.Text.RegularExpressions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

public static class CmsStyleGuardCodes
{
    public const string NewCustomProperty = "NewCustomProperty";
    public const string LiteralColor = "LiteralColor";
    public const string LiteralFont = "LiteralFont";
    public const string InlineStyle = "InlineStyle";
    public const string UnknownClass = "UnknownClass";
    public const string PhysicalProperty = "PhysicalProperty";
    public const string PageStylesDisabled = "PageStylesDisabled";
}

public class CmsStyleGuardIssue
{
    public string Code { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    /// <summary>Blocking issues stop an unconfirmed apply; the rest are shown as warnings.</summary>
    public bool IsBlocking { get; set; }
}

public class CmsStyleGuardInput
{
    public string? Html { get; set; }
    public string? PageCss { get; set; }
    public string? GlobalCss { get; set; }
    public string? DesignTokensJson { get; set; }
    public bool AllowPageLevelStyles { get; set; }

    /// <summary>True only after the user explicitly asked for and confirmed a new style.</summary>
    public bool UserConfirmedNewStyles { get; set; }
}

/// <summary>
/// Keeps assistant output inside the site's design system: only existing classes and tokens, logical CSS properties,
/// no invented colors, fonts, or custom properties unless the user explicitly confirmed them.
/// </summary>
public class CmsStyleGuard : ITransientDependency
{
    private static readonly Regex CustomPropertyDeclaration = new(@"(?<![\w-])(--[\w-]+)\s*:", RegexOptions.Compiled);
    private static readonly Regex LiteralColorValue = new(@"#[0-9a-fA-F]{3,8}\b|\b(?:rgb|rgba|hsl|hsla|oklch|lab)\s*\(", RegexOptions.Compiled);
    private static readonly Regex FontFamilyDeclaration = new(@"font-family\s*:\s*(?<value>[^;}]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ClassSelector = new(@"\.(-?[_a-zA-Z][\w-]*)", RegexOptions.Compiled);
    private static readonly Regex ClassAttribute = new(@"\bclass\s*=\s*""(?<value>[^""]*)""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex StyleAttribute = new(@"\bstyle\s*=\s*""[^""]+""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex RootBlock = new(@":root\s*\{[^}]*\}", RegexOptions.Compiled);
    private static readonly Regex PhysicalPropertyDeclaration = new(
        @"(?<![\w-])(margin-left|margin-right|padding-left|padding-right|border-left|border-right|left|right)\s*:|text-align\s*:\s*(left|right)\b|float\s*:\s*(left|right)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public virtual List<CmsStyleGuardIssue> Check(CmsStyleGuardInput input)
    {
        var issues = new List<CmsStyleGuardIssue>();
        var pageCss = input.PageCss ?? string.Empty;
        var blockNew = !input.UserConfirmedNewStyles;

        if (!input.AllowPageLevelStyles && !string.IsNullOrWhiteSpace(pageCss) && blockNew)
        {
            issues.Add(Issue(CmsStyleGuardCodes.PageStylesDisabled, "page css", true));
        }

        var tokens = ReadTokenNames(input.DesignTokensJson);
        foreach (var name in CustomPropertyDeclaration.Matches(pageCss).Select(m => m.Groups[1].Value).Distinct())
        {
            if (!tokens.Contains(name))
            {
                issues.Add(Issue(CmsStyleGuardCodes.NewCustomProperty, name, blockNew));
            }
        }

        var cssWithoutRoot = RootBlock.Replace(pageCss, string.Empty);
        foreach (var color in LiteralColorValue.Matches(cssWithoutRoot).Select(m => m.Value).Distinct())
        {
            issues.Add(Issue(CmsStyleGuardCodes.LiteralColor, color.TrimEnd('('), blockNew));
        }

        foreach (Match match in FontFamilyDeclaration.Matches(cssWithoutRoot))
        {
            var value = match.Groups["value"].Value.Trim();
            if (!value.StartsWith("var(", StringComparison.OrdinalIgnoreCase) && value != "inherit")
            {
                issues.Add(Issue(CmsStyleGuardCodes.LiteralFont, value, blockNew));
            }
        }

        var html = CmsInlineDataUris.Shield(input.Html).Html;
        if (StyleAttribute.IsMatch(html))
        {
            issues.Add(Issue(CmsStyleGuardCodes.InlineStyle, "style=\"...\"", blockNew));
        }

        foreach (Match match in PhysicalPropertyDeclaration.Matches(pageCss + "\n" + ExtractInlineStyles(html)))
        {
            issues.Add(Issue(CmsStyleGuardCodes.PhysicalProperty, match.Value.TrimEnd(':').Trim(), false));
        }

        var knownClasses = ReadClasses(input.GlobalCss);
        knownClasses.UnionWith(ReadClasses(pageCss));
        foreach (var cssClass in ReadHtmlClasses(html))
        {
            if (!knownClasses.Contains(cssClass))
            {
                issues.Add(Issue(CmsStyleGuardCodes.UnknownClass, cssClass, false));
            }
        }

        return issues
            .GroupBy(i => i.Code + "|" + i.Detail)
            .Select(g => g.First())
            .ToList();
    }

    public static HashSet<string> ReadTokenNames(string? designTokensJson)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(designTokensJson))
        {
            return names;
        }

        try
        {
            using var document = JsonDocument.Parse(designTokensJson);
            Collect(document.RootElement, names);
        }
        catch (JsonException)
        {
        }

        return names;

        static void Collect(JsonElement element, HashSet<string> names)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (property.Name.StartsWith("--", StringComparison.Ordinal))
                {
                    names.Add(property.Name);
                }

                Collect(property.Value, names);
            }
        }
    }

    public static HashSet<string> ReadClasses(string? css)
    {
        var classes = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(css))
        {
            return classes;
        }

        var withoutBodies = Regex.Replace(css, @"\{[^{}]*\}", "{}");
        foreach (Match match in ClassSelector.Matches(withoutBodies))
        {
            classes.Add(match.Groups[1].Value);
        }

        return classes;
    }

    private static IEnumerable<string> ReadHtmlClasses(string html)
    {
        return ClassAttribute.Matches(html)
            .SelectMany(m => m.Groups["value"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal);
    }

    private static string ExtractInlineStyles(string html)
    {
        return string.Join(";", StyleAttribute.Matches(html).Select(m => m.Value));
    }

    private static CmsStyleGuardIssue Issue(string code, string detail, bool blocking)
    {
        return new CmsStyleGuardIssue { Code = code, Detail = detail, IsBlocking = blocking };
    }
}
