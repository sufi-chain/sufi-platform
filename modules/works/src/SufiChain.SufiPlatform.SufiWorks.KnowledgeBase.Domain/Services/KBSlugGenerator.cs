using System.Text.RegularExpressions;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;

public class KBSlugGenerator : DomainService
{
    private static readonly Regex InvalidCharactersRegex = new("[^a-z0-9\\-_]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SeparatorRegex = new("[-_]{2,}", RegexOptions.Compiled);

    public virtual string GenerateSlug(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new InvalidArticleSlugException(source);
        }

        var slug = source.Trim().ToLowerInvariant().Replace(' ', '-');
        slug = InvalidCharactersRegex.Replace(slug, "-");
        slug = SeparatorRegex.Replace(slug, "-").Trim('-');

        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new InvalidArticleSlugException(source);
        }

        return slug;
    }
}
