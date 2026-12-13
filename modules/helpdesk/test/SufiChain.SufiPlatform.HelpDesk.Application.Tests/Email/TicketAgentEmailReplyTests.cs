using SufiChain.SufiPlatform.HelpDesk.Ticketing.Email;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Application.Tests.Email;

public class TicketAgentEmailReplyTests
{
    [Fact]
    public void Public_email_reply_is_sent_and_an_internal_note_is_not()
    {
        Assert.True(TicketAgentEmailReply.ShouldSend(TicketChannelOrigin.Email, isInternalNote: false));
        Assert.False(TicketAgentEmailReply.ShouldSend(TicketChannelOrigin.Email, isInternalNote: true));
        Assert.False(TicketAgentEmailReply.ShouldSend(TicketChannelOrigin.Web, isInternalNote: false));
        Assert.Equal("customer@gmail.com", TicketAgentEmailReply.CustomerAddress("Alex <customer@gmail.com>"));
        Assert.Equal("Re: Broken printer", TicketAgentEmailReply.Subject("Broken printer"));
        Assert.Equal("Re: Broken printer", TicketAgentEmailReply.Subject("Re: Broken printer"));
        Assert.Equal("in@gmail.com", TicketAgentEmailReply.LastMessageId("thread@gmail.com in@gmail.com"));
    }
}
