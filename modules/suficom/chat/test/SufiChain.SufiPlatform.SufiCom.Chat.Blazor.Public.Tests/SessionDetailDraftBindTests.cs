namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class SessionDetailDraftBindTests
{
    [Fact]
    public void SessionDetail_Composer_StartsEmpty()
    {
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/Admin/ChatSessionDetailPage.razor");
        Assert.Contains("DraftMessage=\"@DraftMessage\"", razor, StringComparison.Ordinal);
        Assert.Contains("DraftText=\"@DraftMessage\"", razor, StringComparison.Ordinal);
        Assert.DoesNotContain("DraftMessage=\"DraftMessage\"", razor, StringComparison.Ordinal);
        Assert.DoesNotContain("DraftText=\"DraftMessage\"", razor, StringComparison.Ordinal);
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor/Pages/Admin/ChatSessionDetailPage.razor.cs");
        Assert.Contains("protected string DraftMessage { get; set; } = string.Empty;", code, StringComparison.Ordinal);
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
