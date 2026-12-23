using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class ChatBotQuestionEngineTests
{
    [Fact]
    public void Free_text_allows_a_custom_answer_and_reads_it()
    {
        var draft = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.FreeText,
            Prompt = "چه متنی روی بنر باشد؟",
            Culture = "fa"
        });

        draft.AllowCustomAnswer.ShouldBeTrue();
        draft.Replies.ShouldBeEmpty();

        var resume = ChatBotQuestionEngine.Read(ChatBotQuestionKind.FreeText, null, "فروش بهاره");
        resume.Accepted.ShouldBeTrue();
        resume.Text.ShouldBe("فروش بهاره");
    }

    [Fact]
    public void Choice_requires_options_and_reads_the_selected_value()
    {
        var error = Should.Throw<Volo.Abp.BusinessException>(() => ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.Choice,
            Prompt = "کدام صفحه؟",
            Culture = "fa"
        }));
        error.Code.ShouldBe(ChatBotErrorCodes.IntakeFlowInvalid);

        var draft = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.Choice,
            Prompt = "کدام صفحه؟",
            Culture = "fa",
            Options = new[] { new ChatBotQuestionOption("home", "خانه"), new ChatBotQuestionOption("about", "درباره") }
        });
        draft.Replies.Count.ShouldBe(2);

        var resume = ChatBotQuestionEngine.Read(ChatBotQuestionKind.Choice, "home", null);
        resume.Accepted.ShouldBeTrue();
        resume.Text.ShouldBe("home");
    }

    [Fact]
    public void Yes_no_uses_persian_labels_by_default_and_english_when_asked()
    {
        var persian = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.YesNo,
            Prompt = "از سازنده سایت استفاده کنم، موافقید؟",
            Culture = "fa"
        });
        persian.Replies.Select(reply => reply.Label).ShouldBe(new[] { "بله", "خیر" });

        var english = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.YesNo,
            Prompt = "I'll use CMS SiteBuilder, OK?",
            Culture = "en"
        });
        english.Replies.Select(reply => reply.Label).ShouldBe(new[] { "Yes", "No" });

        var arabic = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.YesNo,
            Prompt = "هل أستخدم منشئ الموقع؟",
            Culture = "ar"
        });
        arabic.Replies.Select(reply => reply.Label).ShouldBe(new[] { "نعم", "لا" });

        var spanish = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.YesNo,
            Prompt = "¿Uso el creador del sitio?",
            Culture = "es"
        });
        spanish.Replies.Select(reply => reply.Label).ShouldBe(new[] { "Sí", "No" });

        var unspecified = ChatBotQuestionEngine.Prepare(new ChatBotAdHocQuestion
        {
            Kind = ChatBotQuestionKind.YesNo,
            Prompt = "Continue?"
        });
        unspecified.Replies.Select(reply => reply.Label).ShouldBe(new[] { "Yes", "No" });

        var accepted = ChatBotQuestionEngine.Read(ChatBotQuestionKind.YesNo, ChatBotQuestionEngine.YesValue, null);
        accepted.Accepted.ShouldBeTrue();
        accepted.Declined.ShouldBeFalse();

        var declined = ChatBotQuestionEngine.Read(ChatBotQuestionKind.YesNo, ChatBotQuestionEngine.NoValue, null);
        declined.Declined.ShouldBeTrue();
        declined.Accepted.ShouldBeFalse();
    }
}
