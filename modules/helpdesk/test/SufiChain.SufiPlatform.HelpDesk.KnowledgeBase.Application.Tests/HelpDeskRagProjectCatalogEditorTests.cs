using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ai;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Ai;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class HelpDeskRagProjectCatalogEditorTests
{
    private static readonly Guid HooshvareId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ReadyProjectId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid BrokenProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task GetProjects_HooshvareDisabled_StillListsProjectsForEditor()
    {
        var fixture = new Fixture();
        fixture.Catalog.GetAsync(HooshvareId)
            .Throws(new BusinessException(AIHooshvareErrorCodes.HooshvareDisabled).WithData("Id", HooshvareId));
        fixture.Projects.GetListAsync().Returns([fixture.ReadyProject]);

        var projects = await fixture.Service.GetProjectsAsync(HooshvareId);

        projects.Select(project => project.Id).ShouldBe([ReadyProjectId]);
        await fixture.Catalog.DidNotReceive().GetAsync(Arg.Any<Guid>());
        await fixture.Catalog.Received(1).FindExistingAsync(HooshvareId);
    }

    [Fact]
    public async Task Validate_HooshvareFeatureOff_AllowsBindingInEditor()
    {
        var fixture = new Fixture();
        fixture.Catalog.GetAsync(HooshvareId)
            .Throws(new BusinessException(AIHooshvareErrorCodes.HooshvareDisabled));
        fixture.Projects.FindAsync(ReadyProjectId).Returns(fixture.ReadyProject);

        var result = await fixture.Service.ValidateAsync(HooshvareId, [ReadyProjectId]);

        result.ValidProjectIds.ShouldBe([ReadyProjectId]);
        result.InvalidProjects.ShouldBeEmpty();
        await fixture.Catalog.DidNotReceive().GetAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task GetProjects_OneProjectResolveThrows_OthersListed_FailedOneNotReady()
    {
        var fixture = new Fixture();
        fixture.Projects.GetListAsync().Returns([fixture.ReadyProject, fixture.BrokenProject]);
        fixture.Articles.GetPublishedListAsync(BrokenProjectId, Arg.Any<string?>(), Arg.Any<Guid?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("workspace"));
        fixture.Articles.GetPublishedListAsync(ReadyProjectId, Arg.Any<string?>(), Arg.Any<Guid?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var projects = await fixture.Service.GetProjectsAsync(HooshvareId);

        projects.Count.ShouldBe(2);
        projects.Single(project => project.Id == BrokenProjectId).IsRagReady.ShouldBeFalse();
        projects.ShouldContain(project => project.Id == ReadyProjectId);
    }

    private sealed class Fixture
    {
        public IHelpDeskProjectRepository Projects { get; } = Substitute.For<IHelpDeskProjectRepository>();
        public IProjectAiWorkspaceAssignmentRepository Assignments { get; } = Substitute.For<IProjectAiWorkspaceAssignmentRepository>();
        public IKBArticleRepository Articles { get; } = Substitute.For<IKBArticleRepository>();
        public IHooshvareCatalogAppService Catalog { get; } = Substitute.For<IHooshvareCatalogAppService>();
        public IKBProjectAIWorkspaceResolver Workspace { get; } = Substitute.For<IKBProjectAIWorkspaceResolver>();
        public ISufiAIWorkspaceCatalog Workspaces { get; } = Substitute.For<ISufiAIWorkspaceCatalog>();
        public IHooshvareRagProjectBindingRepository Bindings { get; } = Substitute.For<IHooshvareRagProjectBindingRepository>();
        public HelpDeskRagProjectCatalogIntegrationService Service { get; }
        public HelpDeskProject ReadyProject { get; }
        public HelpDeskProject BrokenProject { get; }

        public Fixture()
        {
            ReadyProject = new HelpDeskProject(ReadyProjectId, "Ready", "ready");
            BrokenProject = new HelpDeskProject(BrokenProjectId, "Broken", "broken");
            Catalog.FindExistingAsync(HooshvareId).Returns(new HooshvareCatalogItemDto { Id = HooshvareId, Key = "article" });
            Bindings.GetListByHooshvareAsync(HooshvareId, Arg.Any<string>())
                .Returns([]);
            Articles.GetPublishedListAsync(Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<Guid?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns([]);
            Service = new HelpDeskRagProjectCatalogIntegrationService(
                Projects,
                Assignments,
                Articles,
                Catalog,
                Workspace,
                Workspaces,
                Bindings);
        }
    }
}
