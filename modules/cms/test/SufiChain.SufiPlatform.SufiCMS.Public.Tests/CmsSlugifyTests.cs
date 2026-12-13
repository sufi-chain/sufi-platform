using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public;

public class CmsSlugifyTests
{
    [Fact]
    public void Slugify_En_Basic()
    {
        CmsUi.Slugify("Hello World 2026").ShouldBe("hello-world-2026");
    }

    [Fact]
    public void Slugify_Fa_ZwnjNotSplit()
    {
        var slug = CmsUi.Slugify("می‌خواهم یاد بگیرم");
        slug.ShouldBe("میخواهم-یاد-بگیرم");
        slug.ShouldNotContain("می-");
    }

    [Fact]
    public void Slugify_Fa_KeepsMaddaAndHamza()
    {
        var slug = CmsUi.Slugify("آباد أُردو");
        slug.ShouldContain("آ");
        slug.ShouldContain("أ");
    }

    [Fact]
    public void Slugify_Ar_FoldsYehKaf()
    {
        CmsUi.Slugify("كتاب عربي").ShouldBe(CmsUi.Slugify("کتاب عربی"));
    }

    [Fact]
    public void Slugify_PersianDigits()
    {
        CmsUi.Slugify("درس ۱۲۳").ShouldBe("درس-123");
    }

    [Fact]
    public void Slugify_MaxLength_NoTrailingDash()
    {
        var slug = CmsUi.Slugify(new string('a', 180) + " " + new string('b', 40));
        slug.Length.ShouldBeLessThanOrEqualTo(200);
        slug.ShouldNotEndWith("-");
    }

    [Fact]
    public void CreateDialog_SlugFocused_TitleSyncStops()
    {
        var page = File.ReadAllText(Find("Pages/CmsContentList.razor"));
        var code = File.ReadAllText(Find("Pages/CmsContentList.razor.cs"));
        page.ShouldContain("onfocusin=\"OnNewSlugFocused\"");
        code.ShouldContain("OnNewSlugFocused() => SlugEdited = true");
        code.ShouldContain("if (!SlugEdited)");
    }

    [Fact]
    public void Duplicate_UsesSameSlugRule()
    {
        File.ReadAllText(Find("Pages/CmsContentList.razor.cs")).ShouldContain("CmsUi.Slugify(item.Slug");
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules/cms/src/SufiChain.SufiPlatform.SufiCMS.Blazor",
                relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
