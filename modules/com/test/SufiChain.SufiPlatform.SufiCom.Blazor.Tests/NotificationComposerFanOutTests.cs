using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class NotificationComposerFanOutTests
{
    [Fact]
    public void Split_publishes_one_channel_at_a_time_and_leaves_telegram_out()
    {
        var channels = NotificationChannels.Email | NotificationChannels.Sms | NotificationChannels.Telegram;

        var split = NotificationComposerFanOut.Split(channels);

        split.ShouldBe(new[] { NotificationChannels.Email, NotificationChannels.Sms });
        NotificationComposerFanOut.WithoutTelegram(channels).HasFlag(NotificationChannels.Telegram).ShouldBeFalse();
    }

    [Fact]
    public void ResolveTemplate_uses_the_channel_template_then_the_shared_name()
    {
        var input = new SendNotificationInput
        {
            TemplateName = "Shared",
            ChannelTemplates = new Dictionary<string, string>
            {
                ["Email"] = "Mail.Html",
                ["Sms"] = " "
            }
        };

        NotificationComposerFanOut.ResolveTemplate(input, NotificationChannels.Email).ShouldBe("Mail.Html");
        NotificationComposerFanOut.ResolveTemplate(input, NotificationChannels.Sms).ShouldBe("Shared");
        NotificationComposerFanOut.ResolveTemplate(input, NotificationChannels.Voice).ShouldBe("Shared");
    }

    [Fact]
    public void HasSendableContent_accepts_a_per_channel_template_without_a_shared_name()
    {
        var input = new SendNotificationInput
        {
            ChannelTemplates = new Dictionary<string, string> { ["Telegram"] = "Tg.Hello" }
        };

        NotificationComposerFanOut.HasSendableContent(input).ShouldBeTrue();
        NotificationComposerFanOut.HasSendableContent(new SendNotificationInput()).ShouldBeFalse();
    }
}
