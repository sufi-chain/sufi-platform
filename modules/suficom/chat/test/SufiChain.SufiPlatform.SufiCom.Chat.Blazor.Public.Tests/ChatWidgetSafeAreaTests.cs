namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatWidgetSafeAreaTests
{
    [Fact]
    public void ChatWidget_UsesDvh_AndSafeArea()
    {
        var css = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatWidget.razor.css");
        Assert.Contains("100dvh", css, StringComparison.Ordinal);
        Assert.Contains("safe-area-inset-bottom", css, StringComparison.Ordinal);
        Assert.Contains("--sufi-keyboard-inset", css, StringComparison.Ordinal);
        Assert.DoesNotContain("100vh", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Composer_Keeps44px_WhenAnyPointerIsCoarse()
    {
        var css = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposer.razor.css");
        var fine = css.IndexOf("(pointer: fine)", StringComparison.Ordinal);
        var coarse = css.IndexOf("(any-pointer: coarse)", StringComparison.Ordinal);
        Assert.True(fine >= 0);
        Assert.True(coarse > fine);
        Assert.Contains("--chat-composer-tool-size: 2.75rem", css, StringComparison.Ordinal);
    }

    [Fact]
    public void HooshvarePanelControls_ContainOverscroll()
    {
        var css = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareChatWidget.razor.css");
        Assert.Contains("hooshvare-chat-widget__panel-controls", css, StringComparison.Ordinal);
        Assert.Contains("overscroll-behavior: contain", css, StringComparison.Ordinal);
        Assert.Contains("100dvh", css, StringComparison.Ordinal);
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
        var path = Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), path);
        return File.ReadAllText(path);
    }
}
