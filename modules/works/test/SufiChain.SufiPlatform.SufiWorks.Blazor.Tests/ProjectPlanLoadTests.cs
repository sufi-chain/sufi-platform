using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class ProjectPlanLoadTests : BunitContext
{
    private readonly ITicketSprintAppService _sprints = Substitute.For<ITicketSprintAppService>();
    private readonly ITicketReleaseAppService _releases = Substitute.For<ITicketReleaseAppService>();
    private readonly IUserExceptionInformer _errors = Substitute.For<IUserExceptionInformer>();

    public ProjectPlanLoadTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(_errors);
        _sprints.GetBoardAsync(Arg.Any<GetSprintBoardInput>()).Returns(new TicketSprintBoardDto());
        _sprints.GetEpicProgressAsync(Arg.Any<Guid>()).Returns(new List<TicketEpicProgressDto>());
        _releases.GetRoadmapAsync(Arg.Any<Guid>()).Returns(new TicketRoadmapDto());
        Services.AddSingleton(_sprints);
        Services.AddSingleton(_releases);
        this.AddAuthorization().SetAuthorized("admin");
    }

    [Fact]
    public async Task Plan_loads_once_per_project()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var cut = Render<ProjectPlan>(parameters => parameters.Add(plan => plan.ProjectId, first));

        cut.Render(parameters => parameters.Add(plan => plan.ProjectId, first));
        await _releases.Received(1).GetRoadmapAsync(first);

        cut.Render(parameters => parameters.Add(plan => plan.ProjectId, second));
        await _releases.Received(1).GetRoadmapAsync(second);
    }

    [Fact]
    public void Plan_load_failures_are_reported_to_the_user()
    {
        var cut = Render<ProjectPlan>(parameters => parameters.Add(plan => plan.ProjectId, Guid.NewGuid()));
        _releases.GetRoadmapAsync(Arg.Any<Guid>())
            .Returns(Task.FromException<TicketRoadmapDto>(new InvalidOperationException("roadmap failed")));

        cut.Render(parameters => parameters.Add(plan => plan.ProjectId, Guid.NewGuid()));

        cut.WaitForAssertion(() => Assert.NotEmpty(_errors.ReceivedCalls()));
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer<object>();
        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer<object>();
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
