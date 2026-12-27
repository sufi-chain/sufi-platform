using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// V50: public widget and /support/chat use the shared keyboard inset, safe-area, and a 16px touch font.
/// </summary>
public class LiveChatMobileVisitorTests
{
    [Fact]
    public void VisitorChat_LoadsKeyboardInsetModule()
    {
        var layout = Read("SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor", "Pages", "Public", "LiveChatEmbedLayout.razor");
        layout.ShouldContain("sufi-keyboard-inset.js");
    }

    [Fact]
    public void VisitorChat_CloseButton_HasTouchTarget()
    {
        var css = Read("SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor", "Pages", "Public", "VisitorChat.razor.css");
        css.ShouldContain("min-width: 44px");
        css.ShouldContain("min-height: 44px");
        css.ShouldContain("--sufi-keyboard-inset");
        css.ShouldContain("overscroll-behavior: contain");
        css.ShouldContain("font-size: 16px");
    }

    [Fact]
    public void Widget_UsesSafeArea_AndDynamicViewport()
    {
        var css = Read("SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor", "wwwroot", "css", "livechat-widget.css");
        css.ShouldContain("safe-area-inset-bottom");
        css.ShouldContain("100dvh");
        css.ShouldContain("min-width: 44px");
    }

    [Fact]
    public void PublicLauncher_ClearsTheHomeIndicator()
    {
        var markup = FindRepoFile("modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/Rendering/LiveChatPublicLauncherMarkup.cs");
        markup.ShouldContain("safe-area-inset-bottom");
        markup.ShouldContain("livechat-public-launcher");
    }

    private static string Read(string project, params string[] parts)
    {
        var relative = Path.Combine(parts);
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", project, relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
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
