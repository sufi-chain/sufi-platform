using SufiChain.SufiPlatform.FileManager.FileItems;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public class ChatAttachmentContentReader : IChatAttachmentContentReader, ITransientDependency
{
    private readonly FileItemBlobAccessService _blobs;

    public ChatAttachmentContentReader(FileItemBlobAccessService blobs)
    {
        _blobs = blobs;
    }

    public virtual Task<FileContentResultDto> ReadAsync(Guid fileId)
    {
        return _blobs.GetContentForIntegrationAsync(fileId);
    }
}
