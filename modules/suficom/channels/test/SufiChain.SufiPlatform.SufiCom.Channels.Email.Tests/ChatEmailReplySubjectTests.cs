using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Templates;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class ChatEmailReplySubjectTests
{
    [Fact]
    public void EmailReply_Subject_UsesSessionTitle()
    {
        ChatEmailReplyContent.Subject("QA COM-14 test 1516", "Support request")
            .ShouldBe("Re: QA COM-14 test 1516");
        ChatEmailReplyContent.Subject(null, "Support request").ShouldBe("Re: Support request");
        ChatEmailReplyContent.Subject("QA COM-14 test 1516", "Support request")
            .ShouldNotContain("mail.gmail.com");
    }

    [Fact]
    public void EmailReply_Subject_NoDoubleRe()
    {
        ChatEmailReplyContent.Subject("Re: QA COM-14 test 1516", "Support request")
            .ShouldBe("Re: QA COM-14 test 1516");
    }

    [Fact]
    public void EmailReply_SetsInReplyToAndReferences()
    {
        var references = ChatEmailReplyContent.References(
            "thread@gmail.com",
            "<in@gmail.com>");
        references.ShouldBe("thread@gmail.com in@gmail.com");

        var formatted = new HeaderFormatter().Format(references!);
        formatted.ShouldBe("<thread@gmail.com> <in@gmail.com>");
        new HeaderFormatter().Format("in@gmail.com").ShouldBe("<in@gmail.com>");
    }

    private sealed class HeaderFormatter : EmailSmtpSender
    {
        public string Format(string messageId) => FormatMessageId(messageId);
    }
}
