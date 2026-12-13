using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class ChatAgentDeskScopeTests
{
    [Fact]
    public void A_different_project_is_rejected_and_a_missing_one_is_filled()
    {
        var projectId = Guid.NewGuid();
        ChatAgentDeskScope.Begin(projectId, []);
        try
        {
            var wrong = new Dictionary<string, object?> { ["projectId"] = Guid.NewGuid() };
            Should.Throw<BusinessException>(() => ChatAgentDeskScope.Enforce("helpdesk.create_ticket", wrong));

            var missing = new Dictionary<string, object?>();
            ChatAgentDeskScope.Enforce("helpdesk.ticketing.board.summarize", missing);
            missing["projectId"].ShouldBe(projectId);
        }
        finally
        {
            ChatAgentDeskScope.Clear();
        }
    }

    [Fact]
    public void An_unlinked_calendar_is_rejected_and_the_only_calendar_is_filled()
    {
        var calendarId = Guid.NewGuid();
        ChatAgentDeskScope.Begin(null, [calendarId]);
        try
        {
            var wrong = new Dictionary<string, object?> { ["calendarId"] = Guid.NewGuid() };
            Should.Throw<BusinessException>(() => ChatAgentDeskScope.Enforce("calendar.create_event", wrong));

            var missing = new Dictionary<string, object?>();
            ChatAgentDeskScope.Enforce("calendar.create_event", missing);
            missing["calendarId"].ShouldBe(calendarId);
        }
        finally
        {
            ChatAgentDeskScope.Clear();
        }
    }

    [Fact]
    public void The_default_calendar_link_cannot_be_confused_with_a_detachable_one()
    {
        var link = new ChatAgentCalendarLink(Guid.NewGuid(), null, Guid.NewGuid(), null, Guid.NewGuid(), isDefault: true);
        link.IsDefault.ShouldBeTrue();
    }
}
