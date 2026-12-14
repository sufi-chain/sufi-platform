using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class ChatMessageDto : ExtensibleFullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }

    public Guid SessionId { get; set; }

    public string Body { get; set; } = string.Empty;

    public ChatMessageSenderKind SenderKind { get; set; }

    public Guid? SenderUserId { get; set; }

    public string? AnonymousVisitorId { get; set; }

    public bool IsInternal { get; set; }

    public List<Guid> AttachmentFileIds { get; set; } = new();

    public ChatQuestionCardDto? QuestionCard { get; set; }
}
