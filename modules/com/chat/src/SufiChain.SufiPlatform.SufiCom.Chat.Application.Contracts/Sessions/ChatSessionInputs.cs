using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public class CreateChatSessionInput
{
    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

    [StringLength(ChatConsts.MaxTitleLength)]
    public string? Title { get; set; }

    public AccessMode AccessMode { get; set; } = AccessMode.PublicAuthenticated;

    public ConversationKind ConversationKind { get; set; } = ConversationKind.Direct;

    public ChannelOrigin ChannelOrigin { get; set; } = ChannelOrigin.Web;

    /// <summary>
    /// Business channel that created this session. The service accepts it only when that channel belongs to the current tenant.
    /// </summary>
    public Guid? ChannelId { get; set; }

    public Guid? AssistantWorkspaceId { get; set; }

    public string? AssistantWorkspaceName { get; set; }

    public Guid? AssistantId { get; set; }

    public bool ExternalOrchestration { get; set; }

    public ChatSessionOrigin Origin { get; set; } = ChatSessionOrigin.Default;

    public string? AnonymousVisitorId { get; set; }

    public string? AnonymousClientIpHash { get; set; }

    public List<AddChatParticipantInput> Participants { get; set; } = new();
}

public class GetChatSessionListInput : PagedAndSortedResultRequestDto
{
    public ChatSessionStatus? Status { get; set; }

    public ConversationKind? ConversationKind { get; set; }

    public AccessMode? AccessMode { get; set; }

    /// <summary>When set, only sessions assigned to this operator queue are returned.</summary>
    public Guid? QueueId { get; set; }

    /// <summary>When set, only sessions stamped with this business channel are returned.</summary>
    public Guid? ChannelId { get; set; }

    /// <summary>Assistant key prefix, such as SufiCMS. Empty shows every module.</summary>
    public string? Module { get; set; }
}

public class GetOperatorInboxInput : PagedAndSortedResultRequestDto
{
    /// <summary>When set, the operator inbox shows only this channel. The channel must be one the operator can see.</summary>
    public Guid? ChannelId { get; set; }
}

public class TransferChatSessionInput
{
    /// <summary>Destination business channel. The session moves to that channel's default queue.</summary>
    public Guid ChannelId { get; set; }
}

public class ChatInboxChannelDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid? QueueId { get; set; }

    public string? QueueName { get; set; }
}

public class GetMyChatSessionsInput : PagedAndSortedResultRequestDto
{
    public ChatSessionStatus? Status { get; set; }

    public ConversationKind? ConversationKind { get; set; }

    public AccessMode? AccessMode { get; set; }

    public Guid? AssistantId { get; set; }

    public ChatSessionOrigin? Origin { get; set; }

    public bool? ExternalOrchestration { get; set; }
}

public class CloseChatSessionInput
{
    public Guid? ClosedByUserId { get; set; }
}

public class AddChatParticipantInput
{
    public Guid? UserId { get; set; }

    [StringLength(ChatConsts.MaxAnonymousVisitorIdLength)]
    public string? AnonymousVisitorId { get; set; }

    public ChatMessageSenderKind ParticipantKind { get; set; } = ChatMessageSenderKind.Visitor;

    [StringLength(ChatConsts.MaxDisplayNameLength)]
    public string? DisplayName { get; set; }
}

public class GetOrCreateDirectSessionInput
{
    [Required]
    public Guid OtherUserId { get; set; }

    public ChannelOrigin ChannelOrigin { get; set; } = ChannelOrigin.Web;

}

public class CreateGroupChatSessionInput
{
    [StringLength(ChatConsts.MaxTitleLength)]
    public string? Title { get; set; }

    public ChannelOrigin ChannelOrigin { get; set; } = ChannelOrigin.Web;

    public List<AddChatParticipantInput> Participants { get; set; } = new();
}
