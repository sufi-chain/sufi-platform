using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public static class LiveChatInboxSlug
{
    private static readonly Regex InvalidCharacters = new("[^a-z0-9\\-_]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex RepeatedSeparators = new("[-_]{2,}", RegexOptions.Compiled);

    /// <summary>
    /// Latin slug from a display name. Persian and other non-Latin names return null so the
    /// caller can ask for a slug instead of inventing a transliteration.
    /// </summary>
    public static string? TryFromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var slug = name.Trim().ToLowerInvariant().Replace(' ', '-');
        slug = InvalidCharacters.Replace(slug, "-");
        slug = RepeatedSeparators.Replace(slug, "-").Trim('-');
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        return slug.Length <= LiveChatConsts.MaxInboxSlugLength
            ? slug
            : slug[..LiveChatConsts.MaxInboxSlugLength].Trim('-');
    }
}
