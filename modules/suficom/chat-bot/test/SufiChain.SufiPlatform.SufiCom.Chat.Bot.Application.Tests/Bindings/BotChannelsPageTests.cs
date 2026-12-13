using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

public class BotChannelsPageTests
{
    [Fact]
    public void ChannelsPage_Card_ShowsEnabledState()
    {
        var razor = Page();
        Assert.Contains("Binding:Enabled", razor, StringComparison.Ordinal);
        Assert.Contains("Binding:Disabled", razor, StringComparison.Ordinal);
        Assert.Contains("binding.IsEnabled", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void ChannelsPage_Delete_AfterConfirm_CallsDeleteAsync()
    {
        var code = Code();
        Assert.Contains("Message.ConfirmAsync", code, StringComparison.Ordinal);
        Assert.Contains("Bindings.DeleteAsync", code, StringComparison.Ordinal);
        var fa = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/fa.json");
        Assert.Contains("این اتصال حذف شود؟", fa, StringComparison.Ordinal);
    }

    [Fact]
    public void ChannelsPage_Disable_CallsUpdateWithIsEnabledFalse()
    {
        var code = Code();
        var method = code.IndexOf("SetEnabledAsync", StringComparison.Ordinal);
        Assert.True(method > 0);
        var body = code.Substring(method, 500);
        Assert.Contains("UpdateAsync", body, StringComparison.Ordinal);
        Assert.Contains("IsEnabled = enabled", body, StringComparison.Ordinal);
        Assert.Contains("!binding.IsEnabled", Page(), StringComparison.Ordinal);
    }

    [Fact]
    public void ChannelsPage_ReregisterAndRequiredKey_AreLocalized()
    {
        var razor = Page();
        var code = Code();
        Assert.Contains("Binding:ReregisterWebhook", razor, StringComparison.Ordinal);
        Assert.Contains("Binding:WebhookNotRegistered", razor, StringComparison.Ordinal);
        Assert.Contains("RequireBindingKey", code, StringComparison.Ordinal);
        Assert.Contains("Validation:BindingKeyRequired", razor, StringComparison.Ordinal);
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = Read($"modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/{culture}.json");
            Assert.Contains("\"Binding:ReregisterWebhook\"", json, StringComparison.Ordinal);
            Assert.Contains("\"Binding:WebhookNotRegistered\"", json, StringComparison.Ordinal);
            Assert.Contains("\"Validation:BindingKeyRequired\"", json, StringComparison.Ordinal);
        }

        var fa = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/fa.json");
        Assert.Contains("گفت‌وگوی ورودی", fa, StringComparison.Ordinal);
    }

    [Fact]
    public void PanelHost_appsettings_contains_the_telegram_webhook_keys()
    {
        using var doc = System.Text.Json.JsonDocument.Parse(Read(
            "hosts/SufiChain.SufiPlatform.PanelHost/src/SufiChain.SufiPlatform.PanelHost/appsettings.json"));
        var root = doc.RootElement;
        var foreign = root.GetProperty("ForeignHost");
        Assert.False(foreign.GetProperty("Enabled").GetBoolean());
        foreign.GetProperty("BaseUrl");
        foreign.GetProperty("HttpTimeoutSeconds");
        foreign.GetProperty("Payments").GetProperty("BaseUrl");
        foreign.GetProperty("Hmac").GetProperty("SharedKey");
        var telegram = root.GetProperty("TelegramBot");
        Assert.Equal(string.Empty, telegram.GetProperty("WebhookUrl").GetString());
        Assert.Equal(string.Empty, telegram.GetProperty("RelayBaseUrl").GetString());
        Assert.Equal("https://api.telegram.org", telegram.GetProperty("ApiBaseUrl").GetString());
    }

    [Fact]
    public void ChatBotPages_SbTextField_UsesBindOrValueExpression()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var pages = Path.Combine(
            dir!.FullName,
            "modules",
            "suficom",
            "chat-bot",
            "src",
            "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor");
        foreach (var file in Directory.EnumerateFiles(pages, "*.razor", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            var index = 0;
            while ((index = text.IndexOf("<SbTextField", index, StringComparison.Ordinal)) >= 0)
            {
                var selfClose = text.IndexOf("/>", index, StringComparison.Ordinal);
                var close = text.IndexOf("</SbTextField>", index, StringComparison.Ordinal);
                var tagEnd = selfClose >= 0 && (close < 0 || selfClose < close) ? selfClose : close;
                Assert.True(tagEnd > index, file);
                var tag = text.Substring(index, tagEnd - index);
                var binds = tag.Contains("@bind-Value", StringComparison.Ordinal);
                var hasExpression = tag.Contains("ValueExpression", StringComparison.Ordinal);
                Assert.True(binds || hasExpression, file);
                index = tagEnd;
            }
        }
    }

    private static string Page() =>
        Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotChannelsPage.razor");

    private static string Code() =>
        Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotChannelsPage.razor.cs");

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
