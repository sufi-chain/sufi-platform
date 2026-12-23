using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public class BotSessionsPageTests
{
    [Fact]
    public void SessionsPage_Row_LinksToChatSessionDetail()
    {
        var razor = Read("modules/com/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotSessionsPage.razor");
        var code = Read("modules/com/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotSessionsPage.razor.cs");
        Assert.Contains("OpenConversation", razor, StringComparison.Ordinal);
        Assert.Contains("/panel/admin/communications/chat/sessions/", code, StringComparison.Ordinal);
        Assert.Contains("ChatSessionId != Guid.Empty", razor, StringComparison.Ordinal);
        var fa = Read("modules/com/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared/Localization/ChatBot/fa.json");
        Assert.Contains("مشاهده گفت‌وگو", fa, StringComparison.Ordinal);
    }

    [Fact]
    public void SessionsPage_ShowsCreatedColumn()
    {
        var razor = Read("modules/com/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor/Pages/Admin/BotSessionsPage.razor");
        Assert.Contains("Field:Created", razor, StringComparison.Ordinal);
        Assert.Contains("CreationTime", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void Session_list_by_bot_is_capped()
    {
        var ef = Read("modules/com/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore/Repositories/EfCoreBotSessionStateRepository.cs");
        var mongo = Read("modules/com/chat-bot/src/SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB/Repositories/MongoBotSessionStateRepository.cs");
        Assert.Contains("Take(ChatBotConsts.MaxSessionListCount)", ef, StringComparison.Ordinal);
        Assert.Contains("Take(ChatBotConsts.MaxSessionListCount)", mongo, StringComparison.Ordinal);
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
