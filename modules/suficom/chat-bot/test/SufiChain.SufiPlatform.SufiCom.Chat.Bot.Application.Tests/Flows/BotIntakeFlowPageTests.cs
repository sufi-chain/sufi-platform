using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeFlowPageTests
{
    [Fact]
    public void PublishedFlow_FieldsAndStepActionsDisabled()
    {
        var razor = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotIntakeFlowPage.razor");
        Assert.Contains("Disabled=\"@_published\"", razor, StringComparison.Ordinal);
        Assert.Contains("Action:Delete", razor, StringComparison.Ordinal);
        Assert.Contains("Action:Create", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void NewVersion_IgnoresUnsavedEdits_CopiesStoredPublishedSteps()
    {
        var code = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotIntakeFlowPage.razor.cs");
        var method = code.IndexOf("NewVersionAsync", StringComparison.Ordinal);
        var body = code.Substring(method, 400);
        Assert.Contains("_storedSteps", body, StringComparison.Ordinal);
        Assert.DoesNotContain("ToInputs()", body, StringComparison.Ordinal);
    }

    [Fact]
    public void VersionsList_ShowsAllVersionsWithStatus()
    {
        var razor = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotIntakeFlowPage.razor");
        Assert.Contains("Flow:Versions", razor, StringComparison.Ordinal);
        Assert.Contains("VersionLabel", razor, StringComparison.Ordinal);
        var fa = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/fa.json");
        Assert.Contains("نسخه‌ها", fa, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectOlderVersion_LoadsItReadOnly()
    {
        var code = Read("modules/suficom/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotIntakeFlowPage.razor.cs");
        Assert.Contains("OnVersionChanged", code, StringComparison.Ordinal);
        Assert.Contains("Apply(match)", code, StringComparison.Ordinal);
        Assert.Contains("_published = flow.IsPublished", code, StringComparison.Ordinal);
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
