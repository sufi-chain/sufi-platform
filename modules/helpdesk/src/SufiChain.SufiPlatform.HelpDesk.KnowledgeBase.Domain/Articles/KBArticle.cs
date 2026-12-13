using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public class KBArticle : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid ProjectId { get; protected set; }
    public Guid CategoryId { get; protected set; }
    public ArticleStatus Status { get; protected set; }
    public ArticleVisibility Visibility { get; protected set; }
    public long ViewCount { get; protected set; }
    public bool IsIndexed { get; protected set; }
    public DateTime? LastIndexedTime { get; protected set; }

    public virtual HelpDeskProject? HelpDeskProject { get; protected set; }
    public virtual ICollection<KBArticleTranslation> Translations { get; protected set; } = new List<KBArticleTranslation>();
    public virtual ICollection<KBArticleVersion> Versions { get; protected set; } = new List<KBArticleVersion>();
    public virtual ICollection<KBArticleAttachment> Attachments { get; protected set; } = new List<KBArticleAttachment>();
    public int NextVersionNumber => Versions.Count == 0 ? 1 : Versions.Max(x => x.VersionNumber) + 1;

    protected KBArticle()
    {
    }

    public KBArticle(Guid id, Guid projectId, Guid categoryId, Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        CategoryId = categoryId;
        Status = ArticleStatus.Draft;
        Visibility = ArticleVisibility.Public;
    }

    public virtual KBArticleTranslation AddTranslation(Guid translationId, string languageCode, string title, string slug, string content)
    {
        if (Translations.Any(x => string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.DuplicateArticleSlug)
                .WithData("ArticleId", Id)
                .WithData("LanguageCode", languageCode);
        }

        if (Status == ArticleStatus.Archived)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CannotUpdateArchivedArticle)
                .WithData("ArticleId", Id);
        }

        var translation = new KBArticleTranslation(translationId, Id, languageCode, title, slug, content);
        Translations.Add(translation);
        MarkAsNotIndexed();
        return translation;
    }

    public virtual void SetVisibility(ArticleVisibility visibility)
    {
        Visibility = visibility;
    }

    public virtual void MoveToCategory(Guid categoryId)
    {
        CategoryId = categoryId;
        MarkAsNotIndexed();
    }

    public virtual KBArticleTranslation GetTranslation(string languageCode)
    {
        return Translations.FirstOrDefault(x => string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidArticleSlugException(languageCode);
    }

    public virtual KBArticleTranslation? FindTranslation(string languageCode)
    {
        return Translations.FirstOrDefault(x => string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase));
    }

    public virtual KBArticleTranslation GetPreferredTranslation(string? languageCode = null)
    {
        return FindPreferredTranslation(languageCode)
            ?? throw new BusinessException(KnowledgeBaseErrorCodes.InvalidArticleSlug)
                .WithData("ArticleId", Id);
    }

    public virtual KBArticleTranslation? FindPreferredTranslation(string? languageCode = null)
    {
        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            var translation = FindTranslation(languageCode);
            if (translation != null)
            {
                return translation;
            }
        }

        return Translations.OrderBy(x => x.LanguageCode).FirstOrDefault();
    }

    public virtual void UpdateTranslation(string languageCode, string title, string content, DateTime occurredAt)
    {
        if (Status == ArticleStatus.Archived)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CannotUpdateArchivedArticle)
                .WithData("ArticleId", Id);
        }

        var translation = GetTranslation(languageCode);
        translation.Update(title, content);
        MarkAsNotIndexed();
        AddDistributedEvent(ToEto<KBArticleUpdatedEto>(occurredAt, translation));
    }

    public virtual void ChangeTranslationSlug(string languageCode, string slug)
    {
        var translation = GetTranslation(languageCode);
        translation.SetSlug(slug);
        MarkAsNotIndexed();
    }

    public virtual void Publish(DateTime occurredAt)
    {
        if (Status == ArticleStatus.Published)
        {
            throw new ArticleAlreadyPublishedException(Id);
        }

        Status = ArticleStatus.Published;
        foreach (var translation in Translations)
        {
            AddDistributedEvent(ToEto<KBArticlePublishedEto>(occurredAt, translation));
        }
    }

    public virtual void Unpublish(DateTime occurredAt)
    {
        if (Status != ArticleStatus.Published)
        {
            throw new ArticleNotPublishedException(Id);
        }

        Status = ArticleStatus.Draft;
        MarkAsNotIndexed();
        foreach (var translation in Translations)
        {
            AddDistributedEvent(ToEto<KBArticleUnpublishedEto>(occurredAt, translation));
        }
    }

    public virtual void Archive(DateTime occurredAt)
    {
        Status = ArticleStatus.Archived;
        MarkAsNotIndexed();
        foreach (var translation in Translations)
        {
            AddDistributedEvent(ToEto<KBArticleDeletedEto>(occurredAt, translation));
        }
    }

    public virtual void IncrementViewCount()
    {
        ViewCount++;
    }

    public virtual void MarkAsIndexed(DateTime indexedTime)
    {
        IsIndexed = true;
        LastIndexedTime = indexedTime;
    }

    public virtual void MarkAsNotIndexed()
    {
        IsIndexed = false;
        LastIndexedTime = null;
    }

    public virtual void AddVersion(KBArticleVersion version)
    {
        if (version.ArticleId != Id)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleVersionMismatch)
                .WithData("ArticleId", Id)
                .WithData("VersionArticleId", version.ArticleId);
        }

        Versions.Add(version);
    }

    public virtual void AddAttachment(Guid fileId, string fileName, long fileSize, string mimeType, DateTime attachedAt)
    {
        if (Status == ArticleStatus.Archived)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CannotAttachFileToArchivedArticle)
                .WithData("ArticleId", Id);
        }

        if (Attachments.Any(x => x.FileId == fileId))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentAlreadyExists)
                .WithData("ArticleId", Id)
                .WithData("FileId", fileId);
        }

        if (Attachments.Count >= KnowledgeBaseConsts.MaxArticleAttachmentCount)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentLimitExceeded)
                .WithData("ArticleId", Id)
                .WithData("MaxCount", KnowledgeBaseConsts.MaxArticleAttachmentCount);
        }

        Attachments.Add(new KBArticleAttachment(Id, fileId, fileName, fileSize, mimeType, attachedAt));
        MarkAsNotIndexed();
    }

    public virtual void RemoveAttachment(Guid fileId)
    {
        var attachment = Attachments.FirstOrDefault(x => x.FileId == fileId);
        if (attachment == null)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound)
                .WithData("ArticleId", Id)
                .WithData("FileId", fileId);
        }

        Attachments.Remove(attachment);
        MarkAsNotIndexed();
    }

    private T ToEto<T>(DateTime occurredAt, KBArticleTranslation translation) where T : KBArticleEto, new()
    {
        return new T
        {
            Id = Guid.NewGuid(),
            ArticleId = Id,
            ProjectId = ProjectId,
            CategoryId = CategoryId,
            TenantId = TenantId,
            Title = translation.Title,
            Slug = translation.Slug,
            LanguageCode = translation.LanguageCode,
            Status = Status,
            OccurredAt = occurredAt
        };
    }
}
