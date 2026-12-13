using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class InternalNoteTimelineTests
{
    [Fact]
    public void Internal_note_is_not_grouped_with_a_public_reply_from_the_same_operator()
    {
        var harness = new Harness();
        var agent = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var reply = Message(agent, now, internalNote: false);
        var note = Message(agent, now.AddMinutes(1), internalNote: true);

        Assert.False(harness.SameGroup(note, reply));
        Assert.Contains("chat-message-timeline__message--internal", harness.Container(note));
        Assert.DoesNotContain("chat-message-timeline__message--internal", harness.Container(reply));
        Assert.Contains("chat-message-timeline__bubble--internal", harness.Bubble(note));
        Assert.Contains("--sb-color-warning", harness.Background(note));
        Assert.Contains("color-mix", harness.Background(note));
    }

    [Fact]
    public void Two_internal_notes_from_the_same_operator_stay_in_one_group()
    {
        var harness = new Harness();
        var agent = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var first = Message(agent, now, internalNote: true);
        var second = Message(agent, now.AddMinutes(2), internalNote: true);

        Assert.True(harness.SameGroup(second, first));
    }

    private static ChatTimelineMessage Message(Guid agent, DateTime created, bool internalNote) =>
        new()
        {
            Id = Guid.NewGuid(),
            Body = internalNote ? "note" : "reply",
            CreationTime = created,
            SenderKind = ChatMessageSenderKind.Operator,
            SenderUserId = agent,
            IsInternal = internalNote
        };

    private sealed class Harness : ChatMessageTimeline
    {
        public Harness()
        {
            UseDisplayZone(TimeZoneInfo.Utc);
        }

        public bool SameGroup(ChatTimelineMessage current, ChatTimelineMessage other) => IsSameGroup(current, other);

        public string Container(ChatTimelineMessage message) => GetMessageContainerClass(message);

        public string Bubble(ChatTimelineMessage message) => GetBubbleClass(message);

        public string? Background(ChatTimelineMessage message) => GetBubbleBackground(message);
    }
}
