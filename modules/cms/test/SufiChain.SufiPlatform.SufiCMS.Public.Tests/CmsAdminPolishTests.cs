using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Features;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public;

public class CmsAdminPolishTests
{
    [Fact]
    public void EngagementFeature_DefaultsToOn()
    {
        var context = new Volo.Abp.Features.FeatureDefinitionContext();
        new CMSFeatureDefinitionProvider().Define(context);

        var group = context.GetGroupOrNull(CMSFeatures.GroupName);
        group.ShouldNotBeNull();
        group!.Features.Single(item => item.Name == CMSFeatures.EnableEngagement)
            .DefaultValue.ShouldBe("true");
    }

    [Fact]
    public void EngagementModeration_FeatureOff_ThrowsFeatureNotEnabled()
    {
        var service = Read("src/SufiChain.SufiPlatform.SufiCMS.Application/Engagement/EngagementAppServices.cs");
        var at = service.IndexOf("class EngagementModerationAppService", StringComparison.Ordinal);
        var moderation = service[Math.Max(0, at - 120)..];
        moderation.ShouldContain("[RequiresFeature(CMSFeatures.Enable, CMSFeatures.EnableEngagement)]");
        moderation.ShouldContain("CMSErrorCodes.EngagementDisabled");
    }

    [Fact]
    public void CmsFa_HasNoLatinWordsInSeoRedirectKeys()
    {
        var fa = Read("src/SufiChain.SufiPlatform.SufiCMS.Domain.Shared/Localization/Cms/fa.json");
        foreach (var key in new[]
        {
            "Permission:SufiCMS.Seo.ManageRedirects",
            "Seo.CreateRedirect",
            "Seo.EditRedirect",
            "Seo.RedirectType",
            "Seo.Redirects"
        })
        {
            var line = Line(fa, key);
            line.ShouldContain("تغییر مسیر");
            line.ShouldNotContain("redirection");
        }
    }

    [Fact]
    public void AnalyticsTimeline_FirstColumn_IsPeriodAndUserDate()
    {
        var page = Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Pages/AnalyticsDashboardPage.razor");
        var timeline = page[page.IndexOf("Analytics.Timeline", StringComparison.Ordinal)..];
        var firstColumn = timeline.IndexOf("SbColumn", StringComparison.Ordinal);
        var views = timeline.IndexOf("Analytics.Views", StringComparison.Ordinal);
        var head = timeline[firstColumn..views];
        head.ShouldContain("Analytics.Period");
        head.ShouldContain("FormatZoned");
        head.ShouldNotContain("Analytics.From");
        head.ShouldNotContain("ToShortDateString");
    }

    [Fact]
    public void SeoIssuesOnly_LabelWithoutCountWhenUnchecked()
    {
        var page = Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Pages/SeoPage.razor");
        page.ShouldContain("CmsSeo:IssuesOnlyLabel");
        page.ShouldContain("<SbBadge");
        page.ShouldNotContain("string.Format(L[\"CmsSeo:IssuesOnly\"]");
    }

    [Fact]
    public void LocaleSlug_RendersIsolatedLtr()
    {
        Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Pages/SeoPage.razor")
            .ShouldContain("<bdi dir=\"ltr\">@cell.Item.Slug · @cell.Item.Primary.Culture</bdi>");
        Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Pages/CmsContentList.razor")
            .ShouldContain("<bdi dir=\"ltr\">@cell.Item.Slug</bdi>");
        Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Components/Editor/CmsPageMetaPanel.razor")
            .ShouldContain("dir=\"ltr\"");
        Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Pages/CmsPageEditorPage.razor")
            .ShouldContain("dir=\"ltr\" class=\"cms-editor__culture-isolate\"");
    }

    [Fact]
    public void Editor_At375_CollapsesAssistantDock()
    {
        var workspace = Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Components/Editor/CmsEditorWorkspace.razor.css");
        workspace.ShouldContain("@media (max-width: 400px)");
        workspace.ShouldContain("cms-workspace__dock-toggle");
        workspace.ShouldContain("cms-workspace--dock-open");
        var page = Read("src/SufiChain.SufiPlatform.SufiCMS.Blazor/Pages/CmsPageEditorPage.razor.css");
        page.ShouldContain("@media (max-width: 400px)");
        page.ShouldContain("flex-wrap: wrap");
        page.ShouldContain("margin-inline: auto");
    }

    private static string Line(string json, string key)
    {
        var marker = $"\"{key}\"";
        var start = json.IndexOf(marker, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var end = json.IndexOf('\n', start);
        return json[start..end];
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var root = Path.Combine(dir.FullName, "modules", "cms");
            var candidate = Path.Combine(root, relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
