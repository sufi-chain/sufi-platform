using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Controllers;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KnowledgeBaseHttpApiContractTests
{
    [Theory]
    [InlineData(typeof(KBArticleController), "api/works/kb/articles")]
    [InlineData(typeof(KBArticleVersionController), "api/works/kb/articles/{articleId:guid}/versions")]
    [InlineData(typeof(KBProjectController), "api/works/kb/projects")]
    [InlineData(typeof(KBSearchController), "api/works/kb/search")]
    [InlineData(typeof(KBArticleIndexingStatusController), "api/works/kb/articles/indexing-status")]
    [InlineData(typeof(KBRagSmokeTestController), "api/works/kb/ai/rag-smoke-test")]
    public void Should_Use_Stable_KnowledgeBase_Routes(Type controllerType, string route)
    {
        controllerType.GetCustomAttribute<RouteAttribute>()!.Template.ShouldBe(route);
    }

    [Fact]
    public void Article_Controller_Should_Expose_Public_Slug_Route()
    {
        typeof(KBArticleController)
            .GetMethod(nameof(KBArticleController.GetBySlugAsync))!
            .GetCustomAttribute<HttpGetAttribute>()!
            .Template
            .ShouldBe("public/{projectId:guid}/{languageCode}/{slug}");
    }

    [Fact]
    public void Version_Controller_Should_Expose_Restore_Route()
    {
        typeof(KBArticleVersionController)
            .GetMethod(nameof(KBArticleVersionController.RestoreAsync))!
            .GetCustomAttribute<HttpPostAttribute>()!
            .Template
            .ShouldBe("{versionNumber:int}/restore");
    }
}
