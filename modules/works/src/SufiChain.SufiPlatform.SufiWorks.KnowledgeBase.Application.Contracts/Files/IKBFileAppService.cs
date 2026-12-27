using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

public interface IKBFileAppService : IApplicationService
{
    Task<KBArticleAttachmentDto> UploadAsync(KBFileUploadInput input);

    /// <summary>
    /// Links an already-uploaded File Manager file to an article (uploader attach-after-store).
    /// </summary>
    Task<KBArticleAttachmentDto> AttachExistingAsync(KBFileAttachExistingInput input);

    Task<KBArticleAttachmentDto> GetAsync(Guid id);

    Task DeleteAsync(Guid articleId, Guid fileId);
}
