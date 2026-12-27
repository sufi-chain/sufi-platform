using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

public class LiveChatDefaultInboxSettingTests
{
    [Fact]
    public void Tokenless_chat_reads_only_the_designated_default_inbox_setting()
    {
        HelpDeskSettings.LiveChatDefaultInboxId.ShouldBe("SufiWorks.LiveChat.DefaultInboxId");
        LiveChatDefaultInboxSetting.Parse(null).ShouldBeNull();
        LiveChatDefaultInboxSetting.Parse("").ShouldBeNull();
        LiveChatDefaultInboxSetting.Parse(Guid.Empty.ToString("D")).ShouldBeNull();

        var inboxId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        LiveChatDefaultInboxSetting.Parse(inboxId.ToString("D")).ShouldBe(inboxId);
    }
}
