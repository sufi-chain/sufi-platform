using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotEditPageTests
{
    [Fact]
    public void BotEdit_UntickThenToggle_DoesNotReEnable()
    {
        var razor = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotEditPage.razor");
        var code = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotEditPage.razor.cs");
        Assert.DoesNotContain("bind-Value=\"_model.IsEnabled\"", razor, StringComparison.Ordinal);
        Assert.Contains("_savedEnabled", razor, StringComparison.Ordinal);
        var toggle = code.IndexOf("ToggleAsync", StringComparison.Ordinal);
        var body = code.Substring(toggle, 350);
        Assert.Contains("_savedEnabled", body, StringComparison.Ordinal);
        Assert.DoesNotContain("_model?.IsEnabled", body, StringComparison.Ordinal);
    }

    [Fact]
    public void BotEdit_SaveInactive_PersistsAndShowsToast()
    {
        var code = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotEditPage.razor.cs");
        var save = code.IndexOf("SaveAsync", StringComparison.Ordinal);
        var body = code.Substring(save, 400);
        Assert.Contains("_model.IsEnabled = _savedEnabled", body, StringComparison.Ordinal);
        Assert.Contains("Message.SuccessAsync", body, StringComparison.Ordinal);
        Assert.Contains("Apply(", body, StringComparison.Ordinal);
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
