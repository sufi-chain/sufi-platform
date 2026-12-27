using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class ArticleLanguageSwitchTests
{
    [Fact]
    public void Selecting_an_existing_language_keeps_that_translation()
    {
        var view = ArticleLanguageSwitch.Resolve("fa", "fa", "عنوان", "slug", "متن");

        Assert.False(view.IsNew);
        Assert.Equal("fa", view.LanguageCode);
        Assert.Equal("عنوان", view.Title);
        Assert.Equal("متن", view.Content);
    }

    [Fact]
    public void Selecting_a_missing_language_stays_on_that_language_with_empty_fields()
    {
        var view = ArticleLanguageSwitch.Resolve("en", "fa", "عنوان", "slug", "متن");

        Assert.True(view.IsNew);
        Assert.Equal("en", view.LanguageCode);
        Assert.Equal(string.Empty, view.Title);
        Assert.Equal(string.Empty, view.Slug);
        Assert.Equal(string.Empty, view.Content);
    }
}
