using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatTranscriptOrderTests
{
    [Fact]
    public void Equal_clocks_put_the_user_prompt_before_the_card_before_the_reply()
    {
        var time = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
        var reply = Message(Guid.Parse("33333333-3333-3333-3333-333333333333"), "done", ChatMessageSenderKind.Assistant, time);
        var prompt = Message(Guid.Parse("11111111-1111-1111-1111-111111111111"), "make a link", ChatMessageSenderKind.Operator, time);
        var card = Message(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Confirm?", ChatMessageSenderKind.Assistant, time);
        card.QuestionCard = new ChatQuestionCardDto { Id = Guid.NewGuid() };

        var list = new List<ChatMessageDto> { card, reply, prompt };
        list.Sort(ChatTranscriptOrder.Compare);

        Assert.Equal(prompt.Id, list[0].Id);
        Assert.Equal(card.Id, list[1].Id);
        Assert.Equal(reply.Id, list[2].Id);
    }

    [Fact]
    public void ApplyIncoming_sorts_a_card_that_arrives_before_the_prompt()
    {
        var time = DateTime.UtcNow;
        var state = new ChatMessengerState();
        var card = Message(Guid.NewGuid(), "Confirm?", ChatMessageSenderKind.Assistant, time);
        card.QuestionCard = new ChatQuestionCardDto { Id = Guid.NewGuid() };
        var prompt = Message(Guid.NewGuid(), "make a link", ChatMessageSenderKind.Operator, time);

        state.ApplyIncomingMessage(card, null);
        state.ApplyIncomingMessage(prompt, null);

        Assert.Equal(prompt.Id, state.Messages[0].Id);
        Assert.Equal(card.Id, state.Messages[1].Id);
    }

    private static ChatMessageDto Message(Guid id, string body, ChatMessageSenderKind sender, DateTime created) =>
        new()
        {
            Id = id,
            Body = body,
            SenderKind = sender,
            CreationTime = created
        };
}
