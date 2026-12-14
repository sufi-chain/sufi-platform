using System.Net;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages;

public static partial class KbPublicMetaDescription
{
    public static string FromContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        var withoutTags = TagPattern().Replace(content, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        var text = string.Join(
            " ",
            decoded.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        text = SpaceBeforePunctuation().Replace(text, "$1");
        return text.Length <= 160 ? text : text[..157] + "...";
    }

    [GeneratedRegex("<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\s+([.,;:!?])", RegexOptions.CultureInvariant)]
    private static partial Regex SpaceBeforePunctuation();
}
