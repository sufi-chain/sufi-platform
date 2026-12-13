using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// V51: the operator console on a phone has one scroller and lifts the composer with the keyboard inset.
/// </summary>
public class OperatorConsoleMobileTests
{
    [Fact]
    public void OperatorConsole_LoadsKeyboardInsetModule()
    {
        var code = Read("Pages", "Admin", "Console", "OperatorConsole.razor.cs");
        code.ShouldContain("sufi-keyboard-inset.js");
        code.ShouldContain("installKeyboardInset");

        var css = Read("Pages", "Admin", "Console", "OperatorConsole.razor.css");
        css.ShouldContain("--sufi-keyboard-inset");
        css.ShouldContain("overflow: hidden");
        css.ShouldContain("min-height: 0");
        css.ShouldNotContain("min-height: 22rem");
    }

    [Fact]
    public void OperatorConsole_NarrowWithSelection_RendersQueueToggle()
    {
        var razor = Read("Pages", "Admin", "Console", "OperatorConsole.razor");
        razor.ShouldContain("livechat-operator-console__queue-toggle");
        razor.ShouldContain("LiveChat:Queues");

        var code = Read("Pages", "Admin", "Console", "OperatorConsole.razor.cs");
        code.ShouldContain("livechat-operator-console--has-session");
        code.ShouldContain("livechat-operator-console--queue-open");

        var css = Read("Pages", "Admin", "Console", "OperatorConsole.razor.css");
        css.ShouldContain("order: -1");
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
                "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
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
