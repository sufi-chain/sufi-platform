using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class EmailSmtpAcceptanceLogTests
{
    [Fact]
    public void Acceptance_log_names_host_port_and_message_id_without_secrets_or_body()
    {
        const string messageId = "f875f8213ba0451b8f1aa9d292c13ba6@sufichain.com";
        var text = EmailSmtpSender.AcceptedBySmtp("mail.sufichain.com", 25, messageId, "person@gmail.com");

        text.ShouldContain("mail.sufichain.com:25");
        text.ShouldContain(messageId);
        text.ShouldContain("person@gmail.com");
        text.ShouldContain("not mailbox delivery");
        text.ShouldNotContain("password");
        text.ShouldNotContain("delivered to Gmail");
        new HeaderFormatter().Format(messageId).ShouldBe("<" + messageId + ">");
    }

    private sealed class HeaderFormatter : EmailSmtpSender
    {
        public string Format(string messageId) => FormatMessageId(messageId);
    }
}
