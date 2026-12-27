using System.Text.RegularExpressions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public static class HelpDeskProjectSlugNormalizer
{
    public static string Normalize(string value)
    {
        value = Check.NotNullOrWhiteSpace(value, nameof(value));

        var normalized = value.Trim().ToLowerInvariant();
        normalized = Regex.Replace(normalized, @"[^a-z0-9]+", "-");
        normalized = normalized.Trim('-');

        if (string.IsNullOrWhiteSpace(normalized))
        {
            normalized = "project";
        }

        return Truncate(normalized, HelpDeskConsts.MaxProjectSlugLength);
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength].TrimEnd('-');
    }
}
