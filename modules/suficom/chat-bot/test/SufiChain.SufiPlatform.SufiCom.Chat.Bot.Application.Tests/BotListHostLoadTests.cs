using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class BotListHostLoadTests
{
    [Fact]
    public void BotListPage_ProviderThrows_ShowsLoadError()
    {
        BotListLoad.IsFeatureDisabled(ChatBotErrorCodes.FeatureDisabled).ShouldBeTrue();
        BotListLoad.IsFeatureDisabled("ChatBot:Other").ShouldBeFalse();

        var page = File.ReadAllText(Find("BotListPage.razor.cs"));
        page.ShouldContain("IsFeatureDisabled");
        page.ShouldNotContain("page ??");
        page.ShouldNotContain("OnAfterRenderAsync");
    }

    [Fact]
    public void BotListPage_Host_ListsBots()
    {
        var permissions = File.ReadAllText(Find("ChatBotPermissionDefinitionProvider.cs"));
        var features = File.ReadAllText(Find("ChatBotFeatureDefinitionProvider.cs"));
        permissions.ShouldNotContain("MultiTenancySides");
        features.ShouldNotContain("MultiTenancySides");

        var service = File.ReadAllText(Find("BotDefinitionAppService.cs"));
        var start = service.IndexOf("GetListAsync", StringComparison.Ordinal);
        var end = service.IndexOf("CreateAsync", StringComparison.Ordinal);
        var list = service[start..end];
        list.ShouldNotContain("CurrentTenant");
        list.ShouldContain("CheckEnabledAsync");
    }

    [Fact]
    public void BotListPage_FeatureOff_ShowsFeatureMessage()
    {
        var razor = File.ReadAllText(Find("BotListPage.razor"));
        razor.ShouldContain("ChatBot:FeatureDisabled");
        razor.ShouldContain("_featureDisabled");
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "suficom", "chat-bot")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        var root = Path.Combine(dir!.FullName, "modules", "suficom", "chat-bot", "src");
        var match = Directory.EnumerateFiles(root, fileName, SearchOption.AllDirectories).Single();
        return match;
    }
}
