namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// sufi-chain#551: ShowComposer=false still hides the shared composer.
/// Workspace chat is the caller that sets it false, and only until a saved session is open.
/// That page re-renders on messenger state so Stop is on the shell composer for the turn.
/// </summary>
public class SessionComposerStaysMountedTests
{
    [Fact]
    public void ShowComposer_false_still_hides_the_shell_composer()
    {
        var razor = Read("ChatMessengerShell.razor");
        var code = Read("ChatMessengerShell.razor.cs");
        var sessionBranch = razor.Split("chat-messenger-shell__empty-selection", 2)[0];

        Assert.Contains("State.SelectedSessionId.HasValue", sessionBranch);
        Assert.Contains("@if (ShowComposer)", sessionBranch);
        Assert.Contains("if (!ShowComposer)", code);
        Assert.DoesNotContain("!ShowComposer && !State.SelectedSessionId.HasValue", code);

        var workspace = ReadWorkspaceChat();
        Assert.Contains("ShowComposer=\"@HasSelectedSession\"", workspace);
        Assert.Contains("OnStop=\"StopTurnAsync\"", workspace);
    }

    private static string Read(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "src",
                "SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public",
                "Components",
                fileName);
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(fileName + " not found above " + AppContext.BaseDirectory);
    }

    private static string ReadWorkspaceChat()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "sufi-platform",
                "modules",
                "ai",
                "src",
                "SufiChain.SufiPlatform.SufiAI.Blazor",
                "Pages",
                "AI",
                "WorkspaceChat.razor");
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("WorkspaceChat.razor not found above " + AppContext.BaseDirectory);
    }
}
