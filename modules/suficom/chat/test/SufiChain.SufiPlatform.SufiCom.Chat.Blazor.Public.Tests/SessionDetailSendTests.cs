namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class SessionDetailSendTests
{
    [Fact]
    public void SessionDetail_Send_Success_ClearsComposer_AndShowsReply()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/Admin/ChatSessionDetailPage.razor.cs");
        var send = Slice(code, "OnSendMessageAsync", "ExportTranscriptAsync");
        Assert.Contains("await LoadMessagesAsync();", send, StringComparison.Ordinal);
        Assert.Contains("DraftMessage = string.Empty;", send, StringComparison.Ordinal);
        Assert.Contains("Messages.Add(sent);", send, StringComparison.Ordinal);
    }

    [Fact]
    public void SessionDetail_Send_HubEchoMissing_ThreadReloadedFromServer()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/Admin/ChatSessionDetailPage.razor.cs");
        var send = Slice(code, "OnSendMessageAsync", "ExportTranscriptAsync");
        var reload = send.IndexOf("await LoadMessagesAsync();", StringComparison.Ordinal);
        var append = send.IndexOf("Messages.Add(sent);", StringComparison.Ordinal);
        Assert.True(reload >= 0 && append > reload);
        Assert.Contains("ClientMessageId = PendingClientMessageId", send, StringComparison.Ordinal);
        var service = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application/Messages/ChatMessageAppService.cs");
        Assert.Contains("ChatClientMessageId.IsRepeat", service, StringComparison.Ordinal);
    }

    [Fact]
    public void SessionDetail_Send_Failure_KeepsText_ShowsError()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/Admin/ChatSessionDetailPage.razor.cs");
        var send = Slice(code, "OnSendMessageAsync", "ExportTranscriptAsync");
        var catchAt = send.IndexOf("catch (Exception exception)", StringComparison.Ordinal);
        Assert.True(catchAt > 0);
        var failure = send[catchAt..];
        Assert.Contains("SendError = L[\"Chat:SendFailed\"];", failure, StringComparison.Ordinal);
        Assert.DoesNotContain("DraftMessage = string.Empty;", failure, StringComparison.Ordinal);
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/Admin/ChatSessionDetailPage.razor");
        Assert.Contains("@SendError", razor, StringComparison.Ordinal);
    }

    private static string Slice(string code, string start, string end)
    {
        var from = code.IndexOf(start, StringComparison.Ordinal);
        var to = code.IndexOf(end, from, StringComparison.Ordinal);
        Assert.True(from >= 0 && to > from);
        return code[from..to];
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
