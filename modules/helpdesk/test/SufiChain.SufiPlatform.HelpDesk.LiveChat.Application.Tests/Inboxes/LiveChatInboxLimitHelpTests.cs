using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatInboxLimitHelpTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void MaxAiLimitHelp_ExistsBesideTheLabels(string culture)
    {
        var json = File.ReadAllText(Find(culture + ".json"));
        json.ShouldContain("\"LiveChat:MaxAiRepliesPerSession\"");
        json.ShouldContain("\"LiveChat:MaxAiTokensPerSession\"");
        json.ShouldContain("\"LiveChat:MaxAiRepliesPerSessionHelp\"");
        json.ShouldContain("\"LiveChat:MaxAiTokensPerSessionHelp\"");
        if (culture == "fa")
        {
            json.ShouldContain("گفت‌وگو");
        }
    }

    [Fact]
    public void InboxEditor_ShowsHelpUnderBothLimitFields()
    {
        var razor = File.ReadAllText(Find("LiveChatInboxEditorPage.razor"));
        razor.ShouldContain("LiveChat:MaxAiRepliesPerSessionHelp");
        razor.ShouldContain("LiveChat:MaxAiTokensPerSessionHelp");
        razor.ShouldContain("HelperText");
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "helpdesk")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        var root = Path.Combine(dir!.FullName, "modules", "helpdesk", "src");
        return Directory.EnumerateFiles(root, fileName, SearchOption.AllDirectories).Single(path =>
            fileName.EndsWith(".json", StringComparison.Ordinal)
                ? path.Contains($"{Path.DirectorySeparatorChar}LiveChat{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                : path.EndsWith(fileName, StringComparison.Ordinal));
    }
}
