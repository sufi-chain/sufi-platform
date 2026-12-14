using System;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public interface IChatAttachmentReadService
{
    Task<ChatAttachmentLinkDto?> FindLinkAsync(Guid sessionId, Guid fileId, string? visitorToken = null);

    Task<ChatAttachmentContentDto> ReadAsync(Guid sessionId, Guid fileId, string? visitorToken = null);
}
