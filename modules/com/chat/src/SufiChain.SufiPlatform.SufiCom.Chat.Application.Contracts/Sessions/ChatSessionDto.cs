using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public class ChatSessionDto : ExtensibleFullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }

    public string? Title { get; set; }

    public AccessMode AccessMode { get; set; }

    public ConversationKind ConversationKind { get; set; }

    public ChannelOrigin ChannelOrigin { get; set; }

    public ChatSessionStatus Status { get; set; }

    public Guid? AssistantWorkspaceId { get; set; }

    public string? AssistantWorkspaceName { get; set; }

    public Guid? AssistantId { get; set; }

    public bool IsExternallyOrchestrated { get; set; }

    public ChatSessionOrigin Origin { get; set; }

    public DateTime? LastMessageTime { get; set; }

    /// <summary>SufiForms submission linked from this conversation. Null when there is none.</summary>
    public Guid? FormRecordId { get; set; }

    /// <summary>Business channel this conversation belongs to.</summary>
    public Guid? ChannelId { get; set; }

    public string? ChannelName { get; set; }

    /// <summary>Operator queue copied from the channel.</summary>
    public Guid? QueueId { get; set; }

    public string? QueueName { get; set; }

    /// <summary>CRM contact linked from the Telegram or email sender.</summary>
    public Guid? ContactId { get; set; }

    public string? ContactDisplayName { get; set; }

    public List<ChatParticipantDto> Participants { get; set; } = new();
}

public class ChatSessionListDto : ExtensibleFullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }

    public string? Title { get; set; }

    public AccessMode AccessMode { get; set; }

    public ConversationKind ConversationKind { get; set; }

    public ChannelOrigin ChannelOrigin { get; set; }

    public ChatSessionStatus Status { get; set; }

    public Guid? AssistantWorkspaceId { get; set; }

    public string? AssistantWorkspaceName { get; set; }

    public Guid? AssistantId { get; set; }

    public bool IsExternallyOrchestrated { get; set; }

    public ChatSessionOrigin Origin { get; set; }

    public DateTime? LastMessageTime { get; set; }

    /// <summary>SufiForms submission linked from this conversation. Null when there is none.</summary>
    public Guid? FormRecordId { get; set; }

    /// <summary>Business channel this conversation belongs to.</summary>
    public Guid? ChannelId { get; set; }

    public string? ChannelName { get; set; }

    /// <summary>Operator queue copied from the channel.</summary>
    public Guid? QueueId { get; set; }

    public string? QueueName { get; set; }

    /// <summary>CRM contact linked from the Telegram or email sender.</summary>
    public Guid? ContactId { get; set; }

    public string? ContactDisplayName { get; set; }

    public int ParticipantCount { get; set; }
}

public class ChatParticipantDto : EntityDto<Guid>
{
    public Guid? TenantId { get; set; }

    public Guid SessionId { get; set; }

    public Guid? UserId { get; set; }

    public string? AnonymousVisitorId { get; set; }

    public ChatMessageSenderKind ParticipantKind { get; set; }

    public string? DisplayName { get; set; }

    public DateTime JoinedAt { get; set; }

    public DateTime? LeftAt { get; set; }
}
