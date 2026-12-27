using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KBSlugGeneratorTests
{
    [Fact]
    public void GenerateSlug_should_normalize_title()
    {
        var generator = new KBSlugGenerator();
        generator.GenerateSlug("Hello Knowledge Base!").ShouldBe("hello-knowledge-base");
    }
}
