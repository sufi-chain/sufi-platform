using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KBArticleVersion : CreationAuditedEntity<Guid>
{
    public Guid? TenantId { get; protected set; }
    public Guid ArticleId { get; protected set; }
    public string LanguageCode { get; protected set; } = string.Empty;
    public int VersionNumber { get; protected set; }
    public string Title { get; protected set; } = string.Empty;
    public string Content { get; protected set; } = string.Empty;
    public string CommitMessage { get; protected set; } = string.Empty;
    public string? GitCommitHash { get; protected set; }
    public Guid? CreatedBy { get; protected set; }
    public string? AuthorName { get; protected set; }
    public DateTime? PublishedTime { get; protected set; }
    public bool IsDraft { get; protected set; }
    public virtual KBArticle? Article { get; protected set; }

    protected KBArticleVersion()
    {
    }

    public KBArticleVersion(
        Guid id,
        Guid articleId,
        string languageCode,
        int versionNumber,
        string title,
        string content,
        string commitMessage,
        string? gitCommitHash = null,
        Guid? createdBy = null,
        DateTime? publishedTime = null,
        Guid? tenantId = null,
        bool isDraft = false,
        string? authorName = null) : base(id)
    {
        ArticleId = articleId;
        LanguageCode = Check.NotNullOrWhiteSpace(languageCode, nameof(languageCode), KnowledgeBaseConsts.MaxLanguageCodeLength);
        VersionNumber = versionNumber;
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), KnowledgeBaseConsts.MaxArticleTitleLength);
        Content = Check.NotNull(content, nameof(content));
        CommitMessage = Check.NotNullOrWhiteSpace(commitMessage, nameof(commitMessage), KnowledgeBaseConsts.MaxCommitMessageLength);
        GitCommitHash = gitCommitHash;
        CreatedBy = createdBy;
        PublishedTime = publishedTime;
        TenantId = tenantId;
        IsDraft = isDraft;
        AuthorName = string.IsNullOrWhiteSpace(authorName)
            ? null
            : Check.Length(authorName.Trim(), nameof(authorName), KnowledgeBaseConsts.MaxAuthorNameLength);
    }

    public virtual void SetGitCommitHash(string? gitCommitHash)
    {
        GitCommitHash = gitCommitHash;
    }

    public static KBArticleVersion CreateFromArticle(
        Guid id,
        KBArticle article,
        KBArticleTranslation translation,
        string commitMessage,
        string? gitCommitHash = null,
        Guid? createdBy = null,
        DateTime? publishedTime = null,
        bool isDraft = false,
        string? authorName = null)
    {
        return new KBArticleVersion(
            id,
            article.Id,
            translation.LanguageCode,
            article.NextVersionNumber,
            translation.Title,
            translation.Content,
            commitMessage,
            gitCommitHash,
            createdBy,
            publishedTime,
            article.TenantId,
            isDraft,
            authorName);
    }

    public virtual bool IsPubliclyReadable()
    {
        if (IsDraft)
        {
            return false;
        }

        return !CommitMessage.StartsWith(KnowledgeBasePendingPublication.CommitPrefix, StringComparison.Ordinal);
    }
}
