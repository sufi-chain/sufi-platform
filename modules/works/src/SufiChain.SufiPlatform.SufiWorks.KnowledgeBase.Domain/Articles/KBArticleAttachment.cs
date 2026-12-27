using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

public class KBArticleAttachment : Entity<Guid>
{
    public Guid ArticleId { get; protected set; }
    public Guid FileId => Id;
    public string FileName { get; protected set; } = string.Empty;
    public long FileSize { get; protected set; }
    public string MimeType { get; protected set; } = string.Empty;
    public DateTime AttachedAt { get; protected set; }

    protected KBArticleAttachment()
    {
    }

    public KBArticleAttachment(Guid articleId, Guid fileId, string fileName, long fileSize, string mimeType, DateTime attachedAt)
        : base(fileId)
    {
        if (fileSize < 0)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.InvalidArticleAttachmentFileSize)
                .WithData("FileId", fileId)
                .WithData("FileSize", fileSize);
        }

        ArticleId = articleId;
        FileName = Check.NotNullOrWhiteSpace(fileName, nameof(fileName), KnowledgeBaseConsts.MaxAttachmentFileNameLength);
        FileSize = fileSize;
        MimeType = Check.NotNullOrWhiteSpace(mimeType, nameof(mimeType), KnowledgeBaseConsts.MaxAttachmentMimeTypeLength);
        AttachedAt = attachedAt;
    }
}
