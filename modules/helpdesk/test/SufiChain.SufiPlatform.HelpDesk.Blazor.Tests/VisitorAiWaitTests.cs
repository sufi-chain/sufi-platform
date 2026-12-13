using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Public;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor;

public class VisitorAiWaitTests
{
    [Fact]
    public void Send_SessionAi_ShowsThinkingUntilAssistantReply()
    {
        Assert.True(VisitorAiWait.ShouldEnter(HandoffMode.Ai, inboxStartsWithAi: false, assistantReplyAfterVisitor: false));
        Assert.False(VisitorAiWait.ShouldEnter(HandoffMode.Ai, inboxStartsWithAi: false, assistantReplyAfterVisitor: true));
    }

    [Fact]
    public void Send_SessionTurnsAiAfterPoll_ShowsThinking()
    {
        Assert.False(VisitorAiWait.ShouldEnter(HandoffMode.Waiting, inboxStartsWithAi: false, assistantReplyAfterVisitor: false));
        Assert.True(VisitorAiWait.ShouldEnter(HandoffMode.Waiting, inboxStartsWithAi: true, assistantReplyAfterVisitor: false));
        Assert.True(VisitorAiWait.ShouldEnter(HandoffMode.Ai, inboxStartsWithAi: true, assistantReplyAfterVisitor: false));
    }

    [Fact]
    public void SystemNoticeAfterSend_DoesNotEndThinking()
    {
        Assert.True(VisitorAiWait.ShouldEnter(HandoffMode.Ai, inboxStartsWithAi: true, assistantReplyAfterVisitor: false));
    }

    [Fact]
    public void Handoff_EndsThinking()
    {
        Assert.False(VisitorAiWait.ShouldEnter(HandoffMode.Operator, inboxStartsWithAi: true, assistantReplyAfterVisitor: false));
    }

    [Fact]
    public void SessionClosed_EndsThinking()
    {
        var page = File.ReadAllText(Find("VisitorChat.razor.cs"));
        var clear = page.IndexOf("ClearActiveVisitorSessionAsync", StringComparison.Ordinal);
        var complete = page.IndexOf("CompleteAiResponseWait()", clear, StringComparison.Ordinal);
        Assert.True(complete > clear);
    }

    [Theory]
    [InlineData("en", "Thinking…")]
    [InlineData("fa", "در حال فکر کردن…")]
    public void Thinking_UsesLocalizedText(string culture, string text)
    {
        var json = File.ReadAllText(FindChatPublic(culture));
        Assert.Contains($"\"Messenger:AiThinking\": \"{text}\"", json);
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "helpdesk")))
        {
            dir = dir.Parent;
        }

        return Directory.EnumerateFiles(
            Path.Combine(dir!.FullName, "modules", "helpdesk", "src"),
            fileName,
            SearchOption.AllDirectories).Single();
    }

    private static string FindChatPublic(string culture)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "suficom", "chat")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(
            dir!.FullName,
            "modules",
            "suficom",
            "chat",
            "src",
            "SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public",
            "Localization",
            "ChatPublic",
            culture + ".json");
    }
}
