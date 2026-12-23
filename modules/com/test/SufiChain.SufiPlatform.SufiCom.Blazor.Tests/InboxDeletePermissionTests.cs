using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class InboxDeletePermissionTests
{
    [Fact]
    public void Inbox_delete_uses_the_delete_permission()
    {
        var page = File.ReadAllText(FindRepoFile("src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Inbox.razor.cs"));
        page.ShouldContain("SufiComPermissions.Inbox.Delete");
        page.ShouldNotContain("_canDelete = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Inbox.Default)");

        var service = File.ReadAllText(FindRepoFile("src", "SufiChain.SufiPlatform.SufiCom.Application", "Inbox", "InboxNotificationAppService.cs"));
        service.ShouldContain("[Authorize(SufiComPermissions.Inbox.Delete)]");
    }

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var nested = Path.Combine(new[] { dir.FullName, "modules", "com" }.Concat(parts).ToArray());
            if (File.Exists(nested))
            {
                return nested;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
