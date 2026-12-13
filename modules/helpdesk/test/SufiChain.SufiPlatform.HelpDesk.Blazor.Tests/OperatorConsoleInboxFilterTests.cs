using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class OperatorConsoleInboxFilterTests
{
    [Fact]
    public void OperatorConsole_InboxFilter_ReachesMyActive()
    {
        var console = Read("SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor", "Pages", "Admin", "Console", "OperatorConsole.razor.cs");
        console.ShouldContain("LoadMyActiveAsync(inboxId)");
        console.ShouldContain("GetMyActiveAsync(inboxId, maxResultCount: 50)");
    }

    private static string Read(string project, params string[] relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(new[] { dir.FullName, "src", project }.Concat(relative).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", relative));
    }
}
