namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public class ChatAttachmentLinkDto
{
    public string Url { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public long Size { get; set; }
}
