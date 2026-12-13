using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatInboxAiDisabledTests
{
    [Fact]
    public void Creating_an_inbox_with_ai_off_does_not_require_an_ai_handoff()
    {
        var inbox = new LiveChatInboxConfig(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Support",
            "support",
            allowAnonymous: true,
            aiEnabled: false);

        inbox.AiEnabled.ShouldBeFalse();
        inbox.AllowOperatorToAiHandoff.ShouldBeFalse();
        inbox.InitialHandoffMode.ShouldBe(LiveChatInitialHandoffMode.StartWithQueue);
    }

    [Fact]
    public void Disabled_ai_drops_start_with_ai_and_operator_handoff()
    {
        var normalized = LiveChatInboxConfig.NormalizeDisabledAi(
            LiveChatInitialHandoffMode.StartWithAi,
            allowOperatorToAiHandoff: true);

        normalized.Mode.ShouldBe(LiveChatInitialHandoffMode.StartWithQueue);
        normalized.AllowOperatorToAiHandoff.ShouldBeFalse();
    }

    [Fact]
    public void Slug_from_a_latin_name_is_filled_and_a_persian_name_is_left_blank()
    {
        LiveChatInboxSlug.TryFromName("QA Inbox").ShouldBe("qa-inbox");
        LiveChatInboxSlug.TryFromName("  ").ShouldBeNull();
        LiveChatInboxSlug.TryFromName("صندوق پشتیبانی").ShouldBeNull();
    }

    [Fact]
    public void Ai_on_still_allows_start_with_ai()
    {
        var inbox = new LiveChatInboxConfig(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Support",
            "support",
            allowAnonymous: true,
            aiEnabled: true);

        inbox.SetHandoffStrategy(
            LiveChatInitialHandoffMode.StartWithAi,
            allowOperatorToAiHandoff: true,
            allowAiToOperatorHandoff: true,
            allowCreateTicket: true,
            autoCreateTicketOnClose: false);

        inbox.InitialHandoffMode.ShouldBe(LiveChatInitialHandoffMode.StartWithAi);
        inbox.AllowOperatorToAiHandoff.ShouldBeTrue();
    }
}
