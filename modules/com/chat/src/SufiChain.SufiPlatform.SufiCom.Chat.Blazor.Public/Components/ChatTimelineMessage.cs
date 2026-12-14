using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

/// <summary>
/// Presentation model for <see cref="ChatMessageTimeline"/>. Chat hosts map
/// <see cref="ChatMessageDto"/>; ticketing, CMS, and playground map their own DTOs.
/// </summary>
public sealed class ChatTimelineMessage
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }

    public ChatMessageSenderKind SenderKind { get; set; }

    public Guid? SenderUserId { get; set; }

    public Guid? CreatorId { get; set; }

    public string? SenderDisplayName { get; set; }

    public bool IsInternal { get; set; }

    /// <summary>
    /// When set, overrides the timeline's current-user "mine" heuristic.
    /// </summary>
    public bool? IsOwn { get; set; }

    public List<Guid> AttachmentFileIds { get; set; } = new();

    public ChatMessageMetadataModel? Metadata { get; set; }

    public ChatQuestionCardDto? QuestionCard { get; set; }

    public object? Payload { get; set; }

    public static ChatTimelineMessage FromChatMessage(ChatMessageDto message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return new ChatTimelineMessage
        {
            Id = message.Id,
            SessionId = message.SessionId,
            Body = message.Body,
            CreationTime = message.CreationTime,
            SenderKind = message.SenderKind,
            SenderUserId = message.SenderUserId,
            CreatorId = message.CreatorId,
            IsInternal = message.IsInternal,
            AttachmentFileIds = message.AttachmentFileIds ?? new List<Guid>(),
            Metadata = ChatMessageMetadata.FromExtraProperties(message.ExtraProperties),
            QuestionCard = message.QuestionCard,
            Payload = message
        };
    }
}
