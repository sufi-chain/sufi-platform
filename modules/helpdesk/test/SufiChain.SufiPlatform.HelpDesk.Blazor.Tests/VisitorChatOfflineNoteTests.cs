using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class VisitorChatOfflineNoteTests
{
    private const string BlazorProject = "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor";

    [Fact]
    public void Open_session_renders_offline_note_when_assigned_operator_is_offline()
    {
        var razor = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor");
        var codeBehind = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor.cs");

        // Pre-start states already had the note; HDL-43 also needs it inside an open session.
        razor.ShouldContain("livechat-visitor-shell__scroll");
        var scrollIndex = razor.IndexOf("livechat-visitor-shell__scroll", StringComparison.Ordinal);
        var noteInScroll = razor.IndexOf("ShowOfflineNote", scrollIndex, StringComparison.Ordinal);
        var noteKeyInScroll = razor.IndexOf("LiveChat:OfflineNote", scrollIndex, StringComparison.Ordinal);
        noteInScroll.ShouldBeGreaterThan(scrollIndex);
        noteKeyInScroll.ShouldBeGreaterThan(noteInScroll);

        codeBehind.ShouldContain("ShowOfflineNote");
        codeBehind.ShouldContain("!_agent.IsAi");
        codeBehind.ShouldContain("LiveChatOperatorPresenceStatus.Offline");
    }

    private static string Read(string project, params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                new[] { dir.FullName, "modules", "helpdesk", "src", project }
                    .Concat(parts)
                    .ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
