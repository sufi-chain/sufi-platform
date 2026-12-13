using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class LiveChatOfflineBannerTests
{
    [Fact]
    public void VisitorWidget_RendersLocalizedReconnectBanner()
    {
        var layout = Read("SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor", "Pages", "Public", "LiveChatEmbedLayout.razor");
        layout.ShouldContain("LiveChatReconnectModal");
        layout.ShouldContain("installOfflineBanner");
        var modal = Read("SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor", "Components", "LiveChatReconnectModal.razor");
        modal.ShouldContain("livechat-reconnect-banner");
        modal.ShouldContain("components-reconnect-modal");
        modal.ShouldContain("LiveChat:OfflineReconnecting");
        modal.ShouldContain("LiveChat:Reconnecting");

        var fa = FindRepoFile("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Domain.Shared/Localization/LiveChat/fa.json");
        fa.ShouldContain("اتصال قطع است؛ در حال اتصال دوباره…");
        var en = FindRepoFile("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Domain.Shared/Localization/LiveChat/en.json");
        en.ShouldContain("Offline, reconnecting…");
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

    private static string FindRepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return File.ReadAllText(Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar)));
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
