namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// V86: composer click-away registers once per open and unregisters before the DotNet ref is disposed.
/// Chat.Blazor.Public.Tests has no bUnit host, so this pins the pairing in source.
/// The clickAway map itself drops a previous listener on register and a rejected invoke.
/// </summary>
public class ComposerClickAwayTests
{
    [Fact]
    public void EmojiPicker_ReRenderWhileOpen_RegistersOnce()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposerEmojiPicker.razor.cs");
        Assert.Contains("!_clickAwayRegistered", code, StringComparison.Ordinal);
        Assert.Contains("_clickAwayRegistered = true", code, StringComparison.Ordinal);
    }

    [Fact]
    public void EmojiPicker_Dispose_UnregistersBeforeRefDispose()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposerEmojiPicker.razor.cs");
        var unregister = code.IndexOf("UnregisterPopoverClickAwayAsync", StringComparison.Ordinal);
        var dispose = code.LastIndexOf("_dotNetRef?.Dispose()", StringComparison.Ordinal);
        Assert.True(unregister >= 0 && dispose > unregister);
    }

    [Fact]
    public void AttachmentMenu_ReRenderWhileOpen_RegistersOnce_AndUnregistersBeforeDispose()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposerAttachmentMenu.razor.cs");
        Assert.Contains("!_clickAwayRegistered", code, StringComparison.Ordinal);
        var unregister = code.IndexOf("UnregisterPopoverClickAwayAsync", StringComparison.Ordinal);
        var dispose = code.LastIndexOf("_dotNetRef?.Dispose()", StringComparison.Ordinal);
        Assert.True(unregister >= 0 && dispose > unregister);
    }

    [Fact]
    public void ClickAway_Dedupe_DropsThePreviousListener()
    {
        var script = Read("independent-projects/sufi-blazor/src/SufiChain.SufiBlazor/wwwroot/sufiblazor.js");
        var register = script.IndexOf("register: function (element, dotNetRef, methodName)", StringComparison.Ordinal);
        var unregister = script.IndexOf("unregister: function (element)", StringComparison.Ordinal);
        Assert.True(register >= 0 && unregister > register);
        var body = script[register..unregister];
        Assert.Contains("sb.clickAway.unregister(element)", body, StringComparison.Ordinal);
        Assert.Contains("pending.catch", body, StringComparison.Ordinal);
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
        var full = Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full) && relative.StartsWith("independent-projects/", StringComparison.Ordinal))
        {
            full = Path.Combine(dir.Parent!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        return File.ReadAllText(full);
    }
}
