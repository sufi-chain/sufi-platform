using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.PublicAccess;

public class KbPublicMetaDescriptionTests
{
    [Fact]
    public void MetaDescription_StripsHtmlTags()
    {
        var text = KbPublicMetaDescription.FromContent("<p>Reset the <strong>link</strong>.</p>");

        Assert.Equal("Reset the link.", text);
        Assert.DoesNotContain("<p>", text);
        Assert.DoesNotContain("<strong>", text);
    }
}
