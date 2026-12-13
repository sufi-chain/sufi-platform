using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class BotListEnabledColumnTests
{
    [Fact]
    public void BotListPage_EnabledColumn_ShowsStateLabel()
    {
        var razor = File.ReadAllText(Find("BotListPage.razor"));
        var start = razor.IndexOf("Field:Enabled", StringComparison.Ordinal);
        var end = razor.IndexOf("Action:Open", StringComparison.Ordinal);
        start.ShouldBeGreaterThan(-1);
        end.ShouldBeGreaterThan(start);
        var column = razor[start..end];
        column.ShouldContain("Status:Enabled");
        column.ShouldContain("Status:Disabled");
        column.ShouldContain("SbBadge");
        column.ShouldContain("SbColor.Success");
        column.ShouldNotContain("Action:Enable");
        column.ShouldNotContain("Action:Disable");
    }

    [Theory]
    [InlineData("en", "Enabled", "Disabled")]
    [InlineData("fa", "فعال", "غیرفعال")]
    [InlineData("ar", "مفعّل", "غير مفعّل")]
    [InlineData("es", "Activo", "Inactivo")]
    public void EnabledStateKeys_ExistInAllCultures(string culture, string enabled, string disabled)
    {
        var json = File.ReadAllText(Find(Path.Combine("Localization", "ChatBot", culture + ".json")));
        json.ShouldContain($"\"Status:Enabled\": \"{enabled}\"");
        json.ShouldContain($"\"Status:Disabled\": \"{disabled}\"");
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "modules", "suficom", "chat-bot", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared", "ChatBotErrorCodes.cs")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        if (fileName.EndsWith(".razor", StringComparison.Ordinal))
        {
            return Path.Combine(dir!.FullName, "modules", "suficom", "chat-bot", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor", "Pages", "Admin", fileName);
        }

        return Path.Combine(dir!.FullName, "modules", "suficom", "chat-bot", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared", fileName);
    }
}
