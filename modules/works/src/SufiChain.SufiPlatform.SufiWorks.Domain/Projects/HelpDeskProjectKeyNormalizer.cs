using System.Text.RegularExpressions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public static class HelpDeskProjectKeyNormalizer
{
    private static readonly Regex KeyPattern = new(
        "^[A-Z]{" + HelpDeskConsts.MinProjectKeyLength + "," + HelpDeskConsts.MaxProjectKeyLength + "}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string Normalize(string? value)
    {
        var key = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!KeyPattern.IsMatch(key))
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectKeyInvalid)
                .WithData("Key", value ?? string.Empty);
        }

        return key;
    }
}
