using System;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.FileManager.FileItems;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public interface IChatAttachmentContentReader
{
    Task<FileContentResultDto> ReadAsync(Guid fileId);
}
