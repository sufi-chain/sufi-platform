using Scriban;
using Scriban.Runtime;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Templates;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class ChatEmailReplyRenderTests
{
    [Theory]
    [InlineData("en", "replied:")]
    [InlineData("fa", "پاسخ داد:")]
    public void ChatEmailReply_RenderedBody_ContainsMessageText(string culture, string verb)
    {
        var model = ChatEmailReplyContent.Create(
            "Alex",
            "QA COM-14 reply <after> DNS fix",
            "QA COM-14 test 1516",
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "Support",
            "Conversation");

        var plain = Render(culture, model);
        plain.ShouldContain("Alex");
        plain.ShouldContain(verb);
        plain.ShouldContain("QA COM-14 reply <after> DNS fix");
        plain.ShouldContain("QA COM-14 test 1516");
        plain.ShouldContain("11111111-1111-1111-1111-111111111111");

        var html = ChatEmailReplyContent.ToHtml(plain);
        html.ShouldContain("QA COM-14 reply &lt;after&gt; DNS fix");
        html.ShouldContain("<br>");
    }

    [Fact]
    public void ChatEmailReply_EmptyTitle_UsesFallback()
    {
        var model = ChatEmailReplyContent.Create(null, "hello <world>", null, Guid.Empty, "Support", "Conversation");
        model.operator_name.ShouldBe("Support");
        model.session_title.ShouldBe("Conversation");
        ChatEmailReplyContent.ToHtml(model.message_body).ShouldBe("hello &lt;world&gt;");
    }

    private static string Render(string culture, ChatEmailReplyModel model)
    {
        var path = FindTemplate(culture);
        var context = new TemplateContext { MemberRenamer = member => member.Name };
        var script = new ScriptObject();
        script["model"] = model;
        context.PushGlobal(script);
        return Template.Parse(File.ReadAllText(path)).Render(context);
    }

    private static string FindTemplate(string culture)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules",
                "suficom",
                "channels",
                "src",
                "SufiChain.SufiPlatform.SufiCom.Channels.Email",
                "Templates",
                "ChatEmailReply",
                culture + ".tpl");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(culture + ".tpl");
    }
}
