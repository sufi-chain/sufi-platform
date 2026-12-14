using SufiChain.SufiPlatform.SufiCMS.Pages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class PageListSummaryTests
{
    [Fact]
    public void Title_prefers_the_default_culture_and_does_not_need_the_variant_body()
    {
        var title = PageListSummary.ChooseTitle("about", "fa", new[]
        {
            new PageListVariantBit { Culture = "en", Title = "About" },
            new PageListVariantBit { Culture = "fa", Title = "درباره" }
        });

        Assert.Equal("درباره", title);
        Assert.Equal("about", PageListSummary.ChooseTitle("about", "fa", Array.Empty<PageListVariantBit>()));
    }
}
