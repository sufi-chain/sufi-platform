using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class OperatorConsoleSuggestReplyTests
{
    [Fact]
    public void Toolbar_HasSuggestReply_AndFillsDraftWithoutSending()
    {
        var razor = Read("Pages", "Admin", "Console", "OperatorConsole.razor");
        var code = Read("Pages", "Admin", "Console", "OperatorConsole.razor.cs");

        razor.ShouldContain("LiveChat:SuggestReply");
        razor.ShouldContain("SuggestReplyAsync");
        code.ShouldContain("AssistAsync");
        code.ShouldContain("GenerateFromPrompt");
        code.ShouldContain("_replyText = result.SuggestedText");
        var suggest = code.IndexOf("private async Task SuggestReplyAsync", StringComparison.Ordinal);
        var next = code.IndexOf("private async Task ReturnToQueueAsync", suggest, StringComparison.Ordinal);
        suggest.ShouldBeGreaterThan(0);
        next.ShouldBeGreaterThan(suggest);
        var method = code[suggest..next];
        method.ShouldNotContain("SendReplyAsync");
        method.ShouldNotContain("SendMessageAsync");
    }

    private static string Read(params string[] parts)
    {
        var relative = Path.Combine(parts);
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "src",
                "SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor",
                relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
