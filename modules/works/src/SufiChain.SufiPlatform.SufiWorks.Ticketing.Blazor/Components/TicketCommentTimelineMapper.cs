using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;

public static class TicketCommentTimelineMapper
{
    public static ChatTimelineMessage ToTimelineMessage(TicketCommentDto comment, string? senderDisplayName = null)
    {
        ArgumentNullException.ThrowIfNull(comment);

        return new ChatTimelineMessage
        {
            Id = comment.Id,
            Body = comment.Body,
            CreationTime = comment.CreationTime,
            SenderKind = MapSenderKind(comment.SenderKind),
            SenderUserId = comment.AuthorUserId,
            CreatorId = comment.CreatorId,
            IsInternal = comment.IsInternalNote,
            SenderDisplayName = senderDisplayName,
            Payload = comment
        };
    }

    public static ChatMessageSenderKind MapSenderKind(HelpDeskMessageSenderKind kind) =>
        kind switch
        {
            HelpDeskMessageSenderKind.Visitor => ChatMessageSenderKind.Visitor,
            HelpDeskMessageSenderKind.Operator => ChatMessageSenderKind.Operator,
            HelpDeskMessageSenderKind.Ai => ChatMessageSenderKind.Assistant,
            HelpDeskMessageSenderKind.System => ChatMessageSenderKind.System,
            HelpDeskMessageSenderKind.InternalNote => ChatMessageSenderKind.Operator,
            _ => ChatMessageSenderKind.Visitor
        };
}
