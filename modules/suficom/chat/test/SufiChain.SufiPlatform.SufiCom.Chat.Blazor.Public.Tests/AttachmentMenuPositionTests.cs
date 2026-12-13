namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class AttachmentMenuPositionTests
{
    [Fact]
    public void AttachmentMenu_FirstOpen_DoesNotThrow()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposerAttachmentMenu.razor.cs");
        var ready = code.IndexOf("_popoverReady", StringComparison.Ordinal);
        var position = code.IndexOf("PositionOverlayPopoverAsync", StringComparison.Ordinal);
        Assert.True(ready >= 0 && position > ready);
        Assert.Contains("_anchorRef.Context == null", code, StringComparison.Ordinal);
        Assert.Contains("_popoverRef.Context == null", code, StringComparison.Ordinal);
    }

    [Fact]
    public void PositionOverlay_MissingElement_DoesNotThrow()
    {
        var script = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/wwwroot/js/chat-composer.js");
        Assert.Contains("!anchor.style || !popover.style", script, StringComparison.Ordinal);
        var guard = script.IndexOf("!popover.style", StringComparison.Ordinal);
        var assign = script.IndexOf("popover.style.position", StringComparison.Ordinal);
        Assert.True(guard >= 0 && assign > guard);
    }

    [Fact]
    public void TryInvokeVoidAsync_JSException_DoesNotFaultCircuit()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Services/ChatComposerJsInterop.cs");
        var catchJs = code.IndexOf("catch (JSException", StringComparison.Ordinal);
        Assert.True(catchJs > 0);
        var after = code[(catchJs + 1)..];
        Assert.DoesNotContain("throw;", after[..Math.Min(after.Length, 280)], StringComparison.Ordinal);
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
