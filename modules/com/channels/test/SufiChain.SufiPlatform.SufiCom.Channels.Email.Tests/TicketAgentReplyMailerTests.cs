using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class TicketAgentReplyMailerTests
{
    [Fact]
    public async Task Public_reply_calls_smtp_with_the_customer_and_threading_headers()
    {
        var sender = Substitute.For<IOutboundEmailSender>();
        sender.SendAsync(
                Arg.Any<EmailChannelConnectorRuntimeSettings>(),
                "customer@gmail.com",
                "Re: Hello",
                "Thanks",
                "reply@sufichain.com",
                "in@gmail.com",
                "thread@gmail.com",
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns("stored@sufichain.com");
        var settings = Substitute.For<ITicketEmailConnectorSettingsReader>();
        settings.GetAsync(Arg.Any<CancellationToken>()).Returns(Configured());

        var messageId = await new TicketAgentReplyMailer(settings, sender).SendAsync(new TicketAgentReplyMail
        {
            To = "customer@gmail.com",
            Subject = "Re: Hello",
            Body = "Thanks",
            InReplyToMessageId = "in@gmail.com",
            References = "thread@gmail.com"
        });

        messageId.ShouldBe("stored@sufichain.com");
    }

    [Fact]
    public async Task Missing_smtp_surfaces_an_error()
    {
        var settings = Substitute.For<ITicketEmailConnectorSettingsReader>();
        settings.GetAsync(Arg.Any<CancellationToken>()).Returns(new TicketEmailConnectorRuntimeSettings());

        var error = await Should.ThrowAsync<BusinessException>(() =>
            new TicketAgentReplyMailer(settings, Substitute.For<IOutboundEmailSender>())
                .SendAsync(new TicketAgentReplyMail { To = "customer@gmail.com", Subject = "Re: Hello", Body = "Thanks" }));

        error.Code.ShouldBe(TicketAgentReplyMail.OutboundNotConfigured);
    }

    private static TicketEmailConnectorRuntimeSettings Configured() => new()
    {
        Enabled = true,
        DefaultFromAddress = "no-reply@sufichain.com",
        ReplyToAddress = "reply@sufichain.com",
        SmtpHost = "mail.sufichain.com",
        SmtpPort = 587
    };
}
