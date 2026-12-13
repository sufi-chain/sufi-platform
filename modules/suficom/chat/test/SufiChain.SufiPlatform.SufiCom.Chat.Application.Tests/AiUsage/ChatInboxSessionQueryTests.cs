using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.AiUsage;

public class ChatInboxSessionQueryTests
{
    private static readonly Guid SessionId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Fact]
    public void Messenger_SelectSession_WritesSessionQuery()
    {
        var next = ChatInboxSessionQuery.WithSession("/panel/portal/communications/chat/inbox?assistantId=abc", SessionId);
        Assert.Contains("session=" + SessionId.ToString("D"), next, StringComparison.Ordinal);
        Assert.Contains("assistantId=abc", next, StringComparison.Ordinal);

        var host = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/ChatMessengerHostBase.cs");
        Assert.Contains("GetUriWithQueryParameter(\"session\"", host, StringComparison.Ordinal);
        Assert.Contains("replace: true", host, StringComparison.Ordinal);
    }

    [Fact]
    public void Messenger_LoadWithSessionQuery_SelectsThatSession()
    {
        Assert.True(ChatInboxSessionQuery.ShouldSelect(SessionId, null, null));
        Assert.False(ChatInboxSessionQuery.ShouldSelect(SessionId, SessionId, null));
        Assert.False(ChatInboxSessionQuery.ShouldSelect(SessionId, null, SessionId));
    }

    [Fact]
    public void Messenger_SessionQueryForeignOrDeleted_IgnoredWithoutError()
    {
        Assert.False(ChatInboxSessionQuery.ShouldSelect(Guid.Empty, null, null));
        Assert.False(ChatInboxSessionQuery.ShouldSelect(null, null, null));

        var host = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/ChatMessengerHostBase.cs");
        var method = host.IndexOf("Task EnsureSessionQueryAsync", StringComparison.Ordinal);
        Assert.True(method > 0);
        var body = host.Substring(method, Math.Min(1800, host.Length - method));
        Assert.Contains("GetAsync", body, StringComparison.Ordinal);
        Assert.Contains("catch", body, StringComparison.Ordinal);
        Assert.DoesNotContain("HandleErrorAsync", body, StringComparison.Ordinal);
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
