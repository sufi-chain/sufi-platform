namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public static class ChatQuestionCardMapper
{
    public static ChatQuestionCardDto ToDto(ChatQuestionCard card)
    {
        return new ChatQuestionCardDto
        {
            Id = card.Id,
            MessageId = card.MessageId,
            Question = card.Question,
            AllowCustomAnswer = card.AllowCustomAnswer,
            IsAnswered = card.AnsweredAt != null,
            AnswerText = card.AnswerText,
            SelectedReplyValue = card.SelectedReplyValue,
            Replies = card.Replies
                .OrderBy(reply => reply.SortOrder)
                .Select(reply => new ChatQuestionReplyDto
                {
                    Value = reply.Value,
                    Label = reply.Label
                })
                .ToList()
        };
    }
}
