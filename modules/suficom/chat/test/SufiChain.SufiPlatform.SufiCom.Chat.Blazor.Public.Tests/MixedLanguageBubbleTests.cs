namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>
/// V64: mixed fa/en bubbles request per-block direction, and titles carry dir=auto.
/// </summary>
public class MixedLanguageBubbleTests
{
    [Fact]
    public void Timeline_AssistantBody_RequestsPerBlockDirection()
    {
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageTimeline.razor");
        Assert.Contains("PerBlockDirection=\"true\"", razor, StringComparison.Ordinal);
        Assert.Contains("TextDirection=\"@GetAssistantDocumentDirection()\"", razor, StringComparison.Ordinal);

        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageTimeline.razor.cs");
        Assert.Contains("UseAssistantLayout ? DocumentDirection : \"auto\"", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Timeline_PlainBody_HasDirAuto()
    {
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageTimeline.razor");
        Assert.Contains("chat-message-timeline__body\" dir=\"auto\"", razor, StringComparison.Ordinal);

        var css = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageTimeline.razor.css");
        Assert.Contains("unicode-bidi: plaintext", css, StringComparison.Ordinal);
    }

    [Fact]
    public void SessionHeader_Title_HasDirAuto()
    {
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatSessionHeader.razor");
        Assert.Contains("dir=\"auto\">@GetSessionTitle()", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void ConversationList_TitleAndPreview_HaveDirAuto()
    {
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatConversationList.razor");
        Assert.Contains("Truncate=\"true\" dir=\"auto\"", razor, StringComparison.Ordinal);
        Assert.Contains("dir=\"auto\"", razor, StringComparison.Ordinal);

        var css = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatConversationList.razor.css");
        Assert.Contains("unicode-bidi: plaintext", css, StringComparison.Ordinal);
        Assert.Contains("text-overflow: ellipsis", css, StringComparison.Ordinal);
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
        return File.ReadAllText(Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
