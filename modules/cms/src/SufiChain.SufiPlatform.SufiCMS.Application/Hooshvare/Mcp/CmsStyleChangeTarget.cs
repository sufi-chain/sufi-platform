using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare.Mcp;

/// <summary>
/// Chooses whether <c>cms.propose_style_change</c> writes the open page or the site design system.
/// An open page wins, including when the model also sends design tokens. Only an explicit site scope
/// updates the site stylesheet.
/// </summary>
public static class CmsStyleChangeTarget
{
    public const string Page = "page";
    public const string Site = "site";

    public static bool AppliesToPage(string? scope, Guid? pageId)
    {
        if (string.Equals(scope, Site, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(scope, Page, StringComparison.OrdinalIgnoreCase) || pageId.HasValue)
        {
            return true;
        }

        return false;
    }
}

/// <summary>
/// Rewrites a style proposal so an attached section does not restyle the page.
/// The model often targets <c>.cms-site</c> or a shortened section id; the editor's selected id wins.
/// </summary>
public static class CmsSectionStyleScope
{
    public static string ScopeToSection(string css, string sectionId)
    {
        var selector = "[data-cms-section=\"" + sectionId.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"]";
        var declarations = ExtractDeclarations(css);
        var body = declarations.Count == 0 ? css.Trim() : string.Join("\n", declarations);
        return selector + " {\n" + body + "\n}";
    }

    private static List<string> ExtractDeclarations(string css)
    {
        var result = new List<string>();
        foreach (Match block in Regex.Matches(css, @"\{([^{}]*)\}"))
        {
            AddDeclarations(result, block.Groups[1].Value);
        }

        if (result.Count == 0 && !css.Contains('{', StringComparison.Ordinal))
        {
            AddDeclarations(result, css);
        }

        return result;
    }

    private static void AddDeclarations(List<string> result, string source)
    {
        foreach (var piece in source.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var declaration = piece.Trim();
            var colon = declaration.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var name = declaration[..colon].Trim();
            if (name.Length == 0 || name.Contains(' ') || name.StartsWith('@') || name.StartsWith("/*", StringComparison.Ordinal))
            {
                continue;
            }

            result.Add("  " + declaration + ";");
        }
    }
}
