using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

/// <summary>
/// Grid text for a workspace. The stored name can end with a short hex suffix and a
/// provider/model in parentheses. The cell shows the name and the provider as separate runs.
/// </summary>
public static class HooshvareWorkspaceCell
{
    private static readonly Regex Parenthetical = new(@"\s*\(([^)]*)\)\s*$", RegexOptions.Compiled);
    private static readonly Regex HashSuffix = new(@"-[0-9a-fA-F]{6,8}$", RegexOptions.Compiled);

    public static string DisplayName(string? workspaceName)
    {
        var name = StripParenthetical(workspaceName);
        return HashSuffix.Replace(name, string.Empty).Trim();
    }

    public static string? ProviderModel(string? workspaceName, string? provider, string? model)
    {
        if (!string.IsNullOrWhiteSpace(provider))
        {
            return string.IsNullOrWhiteSpace(model) ? provider.Trim() : provider.Trim() + " / " + model.Trim();
        }

        var match = Parenthetical.Match(workspaceName ?? string.Empty);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static string StripParenthetical(string? workspaceName)
    {
        var value = workspaceName ?? string.Empty;
        var match = Parenthetical.Match(value);
        return match.Success ? value.Substring(0, match.Index).Trim() : value.Trim();
    }
}
