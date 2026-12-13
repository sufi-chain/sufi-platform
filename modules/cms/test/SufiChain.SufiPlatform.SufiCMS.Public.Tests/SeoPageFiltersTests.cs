using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class SeoPageFiltersTests
{
    [Fact]
    public void Empty_culture_filter_does_not_hide_rows_and_count_matches_list()
    {
        var overview = new List<PageSeoOverviewDto>
        {
            Page("home", "en", metaTitle: null),
            Page("about", "fa", metaTitle: null),
            Page("ok", "en", metaTitle: "Fine title")
        };

        var baseFiltered = SeoPageFilters.BaseFilter(overview, cultureFilter: "", search: null).ToList();
        var issuesOnly = SeoPageFilters.ApplyIssuesOnly(baseFiltered, issuesOnly: true, Issues).ToList();
        var count = SeoPageFilters.IssueCount(baseFiltered, Issues);

        baseFiltered.Count.ShouldBe(3);
        count.ShouldBe(2);
        issuesOnly.Count.ShouldBe(count);
        issuesOnly.Select(p => p.Slug).ShouldBe(["home", "about"]);
    }

    [Fact]
    public void Culture_filter_keeps_count_and_list_in_sync()
    {
        var overview = new List<PageSeoOverviewDto>
        {
            Page("home", "en", metaTitle: null),
            Page("about", "fa", metaTitle: null),
            Page("ok", "en", metaTitle: "Fine title")
        };

        var baseFiltered = SeoPageFilters.BaseFilter(overview, cultureFilter: "en", search: null).ToList();
        var issuesOnly = SeoPageFilters.ApplyIssuesOnly(baseFiltered, issuesOnly: true, Issues).ToList();
        var count = SeoPageFilters.IssueCount(baseFiltered, Issues);

        count.ShouldBe(1);
        issuesOnly.Count.ShouldBe(count);
        issuesOnly.Single().Slug.ShouldBe("home");
    }

    [Fact]
    public void All_languages_show_one_row_per_page_and_keep_every_language()
    {
        var aboutId = Guid.NewGuid();
        var overview = new List<PageSeoOverviewDto>
        {
            Page("about", "fa", metaTitle: null, aboutId),
            Page("about", "en", metaTitle: "About title", aboutId),
            Page("about", "ar", metaTitle: null, aboutId),
            Page("home", "en", metaTitle: "Fine title")
        };

        var baseFiltered = SeoPageFilters.BaseFilter(overview, cultureFilter: null, search: null).ToList();
        SeoPageFilters.GroupsByPage(null).ShouldBeTrue();

        var rows = SeoPageFilters.ToRows(baseFiltered, issuesOnly: false, groupByPage: true, Issues);
        var issuesOnly = SeoPageFilters.ToRows(baseFiltered, issuesOnly: true, groupByPage: true, Issues);
        var count = SeoPageFilters.IssueCount(baseFiltered, Issues, groupByPage: true);

        rows.Select(row => row.Slug).ShouldBe(["about", "home"]);
        rows[0].IsSingleVariant.ShouldBeFalse();
        rows[0].Variants.Select(variant => variant.Culture).ShouldBe(["ar", "en", "fa"]);
        count.ShouldBe(1);
        issuesOnly.Count.ShouldBe(count);
        issuesOnly.Single().Variants.Count.ShouldBe(3);
    }

    [Fact]
    public void Language_filter_keeps_one_row_per_language()
    {
        var aboutId = Guid.NewGuid();
        var overview = new List<PageSeoOverviewDto>
        {
            Page("about", "fa", metaTitle: null, aboutId),
            Page("about", "en", metaTitle: null, aboutId)
        };

        SeoPageFilters.GroupsByPage("en").ShouldBeFalse();
        var baseFiltered = SeoPageFilters.BaseFilter(overview, cultureFilter: "en", search: null).ToList();
        var rows = SeoPageFilters.ToRows(baseFiltered, issuesOnly: false, groupByPage: false, Issues);

        rows.Count.ShouldBe(1);
        rows[0].IsSingleVariant.ShouldBeTrue();
        rows[0].Primary.Culture.ShouldBe("en");
    }

    private static PageSeoOverviewDto Page(string slug, string culture, string? metaTitle, Guid? pageId = null) => new()
    {
        PageId = pageId ?? Guid.NewGuid(),
        Kind = PageKind.Page,
        Slug = slug,
        Culture = culture,
        Title = slug,
        MetaTitle = metaTitle,
        MetaDescription = "Description long enough",
        HasOgImage = true,
        IsPublished = true
    };

    private static List<string> Issues(PageSeoOverviewDto item) => SeoPage.Issues(item);
}
