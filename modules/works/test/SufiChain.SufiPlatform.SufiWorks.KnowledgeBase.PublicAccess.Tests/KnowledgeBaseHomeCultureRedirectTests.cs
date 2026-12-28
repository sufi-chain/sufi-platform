using System.Reflection;
using Microsoft.AspNetCore.Components;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KnowledgeBaseHomeCultureRedirectTests
{
    [Theory]
    [InlineData("fa", "/kb/visitor-support/fa")]
    [InlineData(null, "/kb/visitor-support/en")]
    public async Task Culture_prefixed_home_redirects_to_the_canonical_url(string? language, string expected)
    {
        var projects = Substitute.For<IKBProjectAppService>();
        projects.GetPublicBySlugAsync("visitor-support").Returns(new KBPublicProjectDto
        {
            Id = Guid.NewGuid(),
            Slug = "visitor-support",
            DefaultLanguage = "fa",
            IsActive = true,
            IsKnowledgeBasePublic = true
        });
        var navigation = new RecordingNavigationManager();
        var page = new KnowledgeBaseHome();
        typeof(KnowledgeBaseHome).GetField("_projectAppService", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(page, projects);
        typeof(KnowledgeBasePublicComponentBase).GetProperty("NavigationManager", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(page, navigation);
        typeof(KnowledgeBaseHome).GetProperty(nameof(KnowledgeBaseHome.Culture))!.SetValue(page, "en");
        typeof(KnowledgeBaseHome).GetProperty(nameof(KnowledgeBaseHome.ProjectKey))!.SetValue(page, "visitor-support");
        typeof(KnowledgeBaseHome).GetProperty(nameof(KnowledgeBaseHome.LanguageCode))!.SetValue(page, language);

        await (Task)typeof(KnowledgeBaseHome).GetMethod("OnParametersSetAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(page, null)!;

        navigation.Target.ShouldBe(expected);
    }

    private sealed class RecordingNavigationManager : NavigationManager
    {
        public RecordingNavigationManager() => Initialize("http://localhost/", "http://localhost/en/kb/visitor-support");

        public string? Target { get; private set; }

        protected override void NavigateToCore(string uri, bool forceLoad) => Target = uri;
    }
}
