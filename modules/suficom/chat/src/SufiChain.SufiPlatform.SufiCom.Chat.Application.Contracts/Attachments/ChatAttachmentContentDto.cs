namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public class ChatAttachmentContentDto
{
    public bool IsAllowed { get; set; }

    public byte[]? Content { get; set; }

    public string MimeType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;
}
