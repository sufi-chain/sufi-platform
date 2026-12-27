using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KBArticleTranslation : FullAuditedEntity<Guid>
{
    public Guid ArticleId { get; protected set; }
    public string LanguageCode { get; protected set; } = string.Empty;
    public string Title { get; protected set; } = string.Empty;
    public string Slug { get; protected set; } = string.Empty;
    public string Content { get; protected set; } = string.Empty;
    public string? DraftTitle { get; protected set; }
    public string? DraftContent { get; protected set; }
    public string? DraftSlug { get; protected set; }
    public ArticleVisibility? DraftVisibility { get; protected set; }
    public Guid? DraftCategoryId { get; protected set; }
    public virtual KBArticle? Article { get; protected set; }

    protected KBArticleTranslation()
    {
    }

    public KBArticleTranslation(Guid id, Guid articleId, string languageCode, string title, string slug, string content)
        : base(id)
    {
        ArticleId = articleId;
        LanguageCode = Check.NotNullOrWhiteSpace(languageCode, nameof(languageCode), KnowledgeBaseConsts.MaxLanguageCodeLength);
        SetTitle(title);
        SetSlug(slug);
        SetContent(content);
    }

    public virtual void SetTitle(string title)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), KnowledgeBaseConsts.MaxArticleTitleLength);
    }

    public virtual void SetSlug(string slug)
    {
        Slug = Check.NotNullOrWhiteSpace(slug, nameof(slug), KnowledgeBaseConsts.MaxArticleSlugLength);
    }

    public virtual void SetContent(string content)
    {
        Content = Check.NotNull(content, nameof(content));
    }

    public virtual void Update(string title, string content)
    {
        SetTitle(title);
        SetContent(content);
    }

    public virtual bool HasDraft()
    {
        return DraftTitle != null;
    }

    public virtual void SetDraft(string title, string content, string slug, ArticleVisibility visibility, Guid categoryId)
    {
        DraftTitle = Check.NotNullOrWhiteSpace(title, nameof(title), KnowledgeBaseConsts.MaxArticleTitleLength);
        DraftContent = Check.NotNull(content, nameof(content));
        DraftSlug = Check.NotNullOrWhiteSpace(slug, nameof(slug), KnowledgeBaseConsts.MaxArticleSlugLength);
        DraftVisibility = visibility;
        DraftCategoryId = categoryId;
    }

    public virtual void ClearDraft()
    {
        DraftTitle = null;
        DraftContent = null;
        DraftSlug = null;
        DraftVisibility = null;
        DraftCategoryId = null;
    }
}
