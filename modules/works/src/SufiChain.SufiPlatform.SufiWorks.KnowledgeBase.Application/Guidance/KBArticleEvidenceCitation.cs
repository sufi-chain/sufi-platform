using System.Security.Cryptography;
using System.Text;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;
using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;

internal static class KBArticleEvidenceCitation
{
    public static bool Matches(KBArticleVersion version, KBArticleTranslation translation) =>
        !translation.IsDeleted && version.ArticleId == translation.ArticleId &&
        string.Equals(version.LanguageCode, translation.LanguageCode, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(version.Title, translation.Title, StringComparison.Ordinal) &&
        string.Equals(version.Content, translation.Content, StringComparison.Ordinal);

    public static ProjectGuidanceCitationDto Create(
        HelpDeskProject project,
        KBArticle article,
        KBArticleTranslation translation,
        KBArticleVersion? version)
    {
        var citation = new ProjectGuidanceCitationDto
        {
            ProjectId = project.Id,
            ProjectSlug = project.Slug,
            ArticleId = article.Id,
            ArticleSlug = translation.Slug,
            LanguageCode = translation.LanguageCode,
            Source = $"helpdesk-kb://{project.Slug}/{translation.LanguageCode}/{translation.Slug}"
        };

        // Serve only a snapshot matching currently public content. A private
        // historical draft must not become public through version access.
        if (article.Status != ArticleStatus.Published || article.Visibility != ArticleVisibility.Public ||
            version == null || !Matches(version, translation))
        {
            return citation;
        }

        citation.VersionId = version.Id;
        citation.VersionNumber = version.VersionNumber;
        citation.ContentSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(version.Content))).ToLowerInvariant();
        citation.EvidenceStatus = "versioned-current-public";
        citation.EvidenceToolName = HelpDeskKbGuidanceMcpToolSeedTexts.GetArticleEvidence;
        return citation;
    }
}
