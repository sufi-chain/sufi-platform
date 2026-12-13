using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare.Mcp;

/// <summary>
/// sufi-chain#340: CMS tool errors reached the model as a bare code (<c>CMS:PageDraftNotEmpty</c>,
/// <c>CMS:StyleGuardRejected</c>), so it stopped and told the user about a "technical problem". Each common code has a
/// localized <c>CmsTool:...</c> text that says what was refused and which tool call fixes it. Exception data such as
/// the rejected styles fills the <c>{name}</c> placeholders.
/// </summary>
[ExposeServices(typeof(IMcpToolErrorDescriber), typeof(CmsMcpToolErrorDescriber))]
public class CmsMcpToolErrorDescriber : IMcpToolErrorDescriber, ITransientDependency
{
    public const string KeyPrefix = "CmsTool:";

    private static readonly Regex Placeholder = new(@"\{[A-Za-z]+\}", RegexOptions.Compiled);

    private readonly IStringLocalizer<SufiCMSResource> _localizer;

    public CmsMcpToolErrorDescriber(IStringLocalizer<SufiCMSResource> localizer)
    {
        _localizer = localizer;
    }

    public virtual string? Describe(string code, IReadOnlyDictionary<string, object?> data)
    {
        var prefix = CMSErrorCodes.Namespace + ":";
        if (string.IsNullOrWhiteSpace(code) || !code.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var text = _localizer[KeyPrefix + code[prefix.Length..]];
        if (text.ResourceNotFound || string.IsNullOrWhiteSpace(text.Value))
        {
            return null;
        }

        var value = text.Value;
        foreach (var (key, item) in data)
        {
            value = value.Replace(
                "{" + key + "}",
                Convert.ToString(item, CultureInfo.InvariantCulture) ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);
        }

        return Placeholder.Replace(value, string.Empty);
    }
}
