using Shouldly;
using SufiChain.SufiPlatform.SufiCMS;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPreviewShareUrlTests
{
    [Fact]
    public void CreatePreviewShare_ReturnsAbsoluteUrlOnPublicOrigin()
    {
        var url = CmsPreviewShareUrl.OnPublicOrigin("/cms/share/token", new[] { "news.example.com" });
        url.ShouldBe("https://news.example.com/cms/share/token");
        CmsPreviewShareUrl.IsAbsolute(url).ShouldBeTrue();
    }

    [Fact]
    public void CreatePreviewShare_NoPublicOrigin_FallsBackToRelative()
    {
        var url = CmsPreviewShareUrl.OnPublicOrigin("/cms/share/token", Array.Empty<string>());
        url.ShouldBe("/cms/share/token");
        CmsPreviewShareUrl.IsAbsolute(url).ShouldBeFalse();
    }

    [Fact]
    public void CreatePreviewShare_NoSiteHost_UsesConfiguredPublicOrigin()
    {
        var url = CmsPreviewShareUrl.OnPublicOrigin(
            "/cms/share/token",
            Array.Empty<string>(),
            "https://stage.sufichain.com");
        url.ShouldBe("https://stage.sufichain.com/cms/share/token");
        CmsPreviewShareUrl.IsAbsolute(url).ShouldBeTrue();
    }

    [Fact]
    public void CreatePreviewShare_SkipsTheConsoleHost()
    {
        var url = CmsPreviewShareUrl.OnPublicOrigin(
            "/cms/share/token",
            new[] { "console.sufichain.com" },
            "https://stage.sufichain.com/");
        url.ShouldBe("https://stage.sufichain.com/cms/share/token");
    }

    [Fact]
    public void ShareUrl_Absolute_NotRewrittenToEditorHost()
    {
        var editor = File.ReadAllText(Find("Pages/CmsPageEditorPage.razor.cs"));
        editor.ShouldContain("CmsPreviewShareUrl.IsAbsolute(link.Url) ? link.Url");
        editor.ShouldContain("CmsPreviewShareUrl.OnPublicOrigin");
        editor.ShouldContain("FormatZoned(at, \"g\")");
        editor.ShouldNotContain("FormatZoned(at, \"t\")");
        editor.ShouldContain("FormatZoned(link.ExpiresAt, \"g\")");
        editor.ShouldNotContain("link.ExpiresAt.ToLocalTime()");
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Blazor", relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
