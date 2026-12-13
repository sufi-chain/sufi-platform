using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

public class BotVisitorLinkTests
{
    [Fact]
    public void ChannelsPage_Links_AreAbsoluteForTenantHost()
    {
        Assert.Equal("https://console.example/bot/qa", BotVisitorLinks.Absolute("https://console.example/", "/bot/qa"));
        Assert.Equal("https://console.example/help/qa", BotVisitorLinks.Absolute("https://console.example", "/help/qa"));
    }

    [Fact]
    public void ChannelsPage_NoHostConfigured_FallsBackToRelativeWithHint()
    {
        Assert.Equal("/bot/qa", BotVisitorLinks.Absolute(null, "/bot/qa"));
        Assert.Equal("/help/qa", BotVisitorLinks.Absolute("  ", "/help/qa"));
        var fa = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/fa.json");
        Assert.Contains("Binding:RelativeFallback", fa, StringComparison.Ordinal);
    }

    [Fact]
    public void ChannelsPage_CopyButton_CopiesUrl()
    {
        var code = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotChannelsPage.razor.cs");
        Assert.Contains("navigator.clipboard.writeText", code, StringComparison.Ordinal);
        var razor = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotChannelsPage.razor");
        Assert.Contains("CopyAsync(BotUrl", razor, StringComparison.Ordinal);
        Assert.Contains("CopyAsync(HelpUrl", razor, StringComparison.Ordinal);
        Assert.Contains("کپی نشانی", Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/fa.json"), StringComparison.Ordinal);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
