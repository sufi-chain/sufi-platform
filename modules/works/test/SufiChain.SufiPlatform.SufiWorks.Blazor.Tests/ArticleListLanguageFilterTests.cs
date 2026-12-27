using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;
using Volo.Abp.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class ArticleListLanguageFilterTests
{
    [Fact]
    public void Language_filter_prefers_abp_display_name_over_raw_code()
    {
        var options = new AbpLocalizationOptions();
        options.Languages.Add(new LanguageInfo("fa", "fa", "فارسی"));
        options.Languages.Add(new LanguageInfo("en", "en", "English"));

        var display = ArticleListLanguageLabels.Resolve(
            "fa",
            projectDisplayName: "fa",
            options.Languages);

        display.ShouldBe("فارسی");
        display.ShouldNotBe("fa");
    }

    [Fact]
    public void Language_filter_keeps_explicit_project_display_name()
    {
        var options = new AbpLocalizationOptions();
        options.Languages.Add(new LanguageInfo("fa", "fa", "فارسی"));

        ArticleListLanguageLabels.Resolve("fa", "Persian (project)", options.Languages)
            .ShouldBe("Persian (project)");
    }
}
