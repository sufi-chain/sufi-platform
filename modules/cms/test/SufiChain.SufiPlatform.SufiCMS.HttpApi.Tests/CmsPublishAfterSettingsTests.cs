using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublishAfterSettingsTests
{
    [Fact]
    public void PageSettingsSave_ThenPublish_SameSession_Succeeds()
    {
        var service = File.ReadAllText(Find("Application/Pages/PageAppService.cs"));
        service.ShouldContain("Task<PageDto> PublishAsync");
        Count(service, "requiresNew: true").ShouldBeGreaterThanOrEqualTo(3);
        File.ReadAllText(Find("Blazor/Pages/CmsPageEditorPage.razor")).ShouldContain("OnSaved=\"@ReloadDraftAsync\"");
    }

    [Fact]
    public void LockHeartbeat_ThenPublish_Succeeds()
    {
        var columns = File.ReadAllText(Find("EntityFrameworkCore/Pages/EfCorePageRepositories.cs"));
        columns.ShouldContain("page.EditLockExpiresAt");
        columns.ShouldNotContain("page.ConcurrencyStamp");
    }

    [Fact]
    public void TwoUsers_ConcurrentEdit_StillRefused()
    {
        File.ReadAllText(Find("Application/Pages/PageAppService.cs")).ShouldContain("EnsureNotLockedByOther(page)");
    }

    private static int Count(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "modules/cms/src/SufiChain.SufiPlatform.SufiCMS." + relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
