namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// A pending edit of a published article, stored on the existing version row.
/// The live translation stays what the public page shows until a publisher releases it.
/// </summary>
public static class KnowledgeBasePendingPublication
{
    public const string CommitPrefix = "kb-pending-publication";

    public static string FormatCommit(string slug, ArticleVisibility visibility, Guid categoryId)
    {
        return string.Join('\n', CommitPrefix, slug, visibility.ToString(), categoryId.ToString("D"));
    }

    public static KBArticleVersion? FindLatest(KBArticle article, string languageCode)
    {
        var latest = article.Versions
            .Where(version => string.Equals(version.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(version => version.VersionNumber)
            .ThenByDescending(version => version.CreationTime)
            .FirstOrDefault();

        if (latest == null || !latest.CommitMessage.StartsWith(CommitPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        return latest;
    }

    public static bool TryParse(
        KBArticleVersion version,
        string fallbackSlug,
        ArticleVisibility fallbackVisibility,
        Guid fallbackCategoryId,
        out string slug,
        out ArticleVisibility visibility,
        out Guid categoryId)
    {
        slug = fallbackSlug;
        visibility = fallbackVisibility;
        categoryId = fallbackCategoryId;

        var lines = version.CommitMessage.Split('\n');
        if (lines.Length < 4 || !string.Equals(lines[0], CommitPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(lines[1]))
        {
            slug = lines[1].Trim();
        }

        if (Enum.TryParse<ArticleVisibility>(lines[2], ignoreCase: true, out var parsedVisibility))
        {
            visibility = parsedVisibility;
        }

        if (Guid.TryParse(lines[3], out var parsedCategory))
        {
            categoryId = parsedCategory;
        }

        return true;
    }
}
