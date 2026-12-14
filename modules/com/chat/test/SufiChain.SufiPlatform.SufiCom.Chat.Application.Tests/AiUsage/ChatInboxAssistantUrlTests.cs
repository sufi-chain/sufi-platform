using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.AiUsage;

public class ChatInboxAssistantUrlTests
{
    private static readonly Guid QueryId = Guid.Parse("e2a0aa3e-0eb6-6bc5-bf36-3a240c88deb1");
    private static readonly Guid RouteId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public void Inbox_QueryAssistantId_StartsOrSelectsSession()
    {
        var id = ChatInboxAssistantUrl.Resolve(QueryId, null, null, null, null);
        Assert.Equal(QueryId, id);
    }

    [Fact]
    public void Inbox_RouteAssistantId_StartsOrSelectsSession()
    {
        var id = ChatInboxAssistantUrl.Resolve(null, RouteId, null, null, null);
        Assert.Equal(RouteId, id);
    }

    [Fact]
    public void Inbox_SameComponentNavigation_ToQueryOrRoute_StartsOrSelectsSession()
    {
        var fromQuery = ChatInboxAssistantUrl.Resolve(QueryId, null, null, null, null);
        var fromRoute = ChatInboxAssistantUrl.Resolve(null, RouteId, null, null, null);
        Assert.Equal(QueryId, fromQuery);
        Assert.Equal(RouteId, fromRoute);
        Assert.NotEqual(fromQuery, fromRoute);
    }

    [Fact]
    public void Inbox_PlusMenu_StillStartsAssistant()
    {
        var code = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Components/ChatInboxQuickActions.razor.cs");
        Assert.Contains("OnStartAssistantChat.InvokeAsync", code, StringComparison.Ordinal);

        var page = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/ChatMessengerPage.razor");
        Assert.Contains("{RouteAssistantId:guid?}", page, StringComparison.Ordinal);
        Assert.DoesNotContain("{AssistantId:", page, StringComparison.Ordinal);

        var host = Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/ChatMessengerHostBase.cs");
        Assert.Contains("OnParametersSetAsync", host, StringComparison.Ordinal);
        Assert.Contains("EnsureStartupAssistantAsync", host, StringComparison.Ordinal);
        Assert.Contains("Chat hub did not connect", host, StringComparison.Ordinal);
        Assert.Contains("InboxCandidateLimit", Read("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application/Sessions/ChatSessionAppService.cs"), StringComparison.Ordinal);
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
