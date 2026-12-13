using SufiChain.SufiPlatform.HelpDesk.Ticketing.Email;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Application.Tests.Email;

public class TicketEmailThreadTests
{
    [Fact]
    public void Same_message_id_is_a_no_op()
    {
        var stored = TicketEmailThread.Append(null, "first@example.com");
        Assert.True(TicketEmailThread.ContainsMessage(stored, "<first@example.com>"));
        Assert.Equal(stored, TicketEmailThread.Append(stored, "first@example.com"));
    }

    [Fact]
    public void Reply_with_in_reply_to_matches_the_stored_id()
    {
        var stored = TicketEmailThread.Append(null, "outbound@example.com");
        var lookup = TicketEmailThread.LookupIds(
            "reply@example.com",
            "<outbound@example.com>",
            null);
        Assert.True(TicketEmailThread.SharesAny(stored, lookup));
        Assert.False(TicketEmailThread.ContainsMessage(stored, "reply@example.com"));
    }

    [Fact]
    public void References_only_matches_and_an_unknown_id_does_not()
    {
        var stored = TicketEmailThread.Append(null, "thread@example.com");
        var references = TicketEmailThread.LookupIds("new@example.com", null, "<thread@example.com> other@example.com");
        Assert.True(TicketEmailThread.SharesAny(stored, references));
        var unknown = TicketEmailThread.LookupIds("fresh@example.com", "missing@example.com", null);
        Assert.False(TicketEmailThread.SharesAny(stored, unknown));
    }
}
