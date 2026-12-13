using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Menus;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class PublicKnowledgeBaseFollowUpTests
{
    [Fact]
    public async Task Anonymous_menu_reads_follow_the_public_project_rule_and_keep_site_menus()
    {
        var fixture = new PublicMenuFixture();
        var menus = new RecordingPublicMenus([fixture.Policy]);

        (await menus.GetTreeAsync(KnowledgeBaseConsts.CategoryMenuContextType, fixture.PrivateProject.Id, KnowledgeBaseConsts.CategoryMenuName))
            .ShouldBeEmpty();
        (await menus.GetTreeAsync(KnowledgeBaseConsts.CategoryMenuContextType, fixture.InactiveProject.Id, KnowledgeBaseConsts.CategoryMenuName))
            .ShouldBeEmpty();
        (await menus.GetTreeAsync(KnowledgeBaseConsts.CategoryMenuContextType, null, KnowledgeBaseConsts.CategoryMenuName))
            .ShouldBeEmpty();
        (await menus.GetTreeAsync(KnowledgeBaseConsts.CategoryMenuContextType, Guid.NewGuid(), KnowledgeBaseConsts.CategoryMenuName))
            .ShouldBeEmpty();
        menus.TreeLoads.ShouldBe(0);

        (await menus.GetTreeAsync(KnowledgeBaseConsts.CategoryMenuContextType, fixture.PublicProject.Id, KnowledgeBaseConsts.CategoryMenuName))
            .Single().DisplayName.ShouldBe(KnowledgeBaseConsts.CategoryMenuContextType);
        (await menus.GetTreeAsync(PublicMenuAnonymousAccess.PublicSiteContextType, null, "Default"))
            .Single().DisplayName.ShouldBe(PublicMenuAnonymousAccess.PublicSiteContextType);
        (await menus.GetTreeAsync(PublicMenuAnonymousAccess.CmsContextType, null, "Header"))
            .Single().DisplayName.ShouldBe(PublicMenuAnonymousAccess.CmsContextType);
        (await menus.FindItemBySlugAsync(KnowledgeBaseConsts.CategoryMenuContextType, fixture.PrivateProject.Id, KnowledgeBaseConsts.CategoryMenuName, "billing"))
            .ShouldBeNull();
        menus.TreeLoads.ShouldBe(3);
        menus.ItemLoads.ShouldBe(0);

        (await menus.FindItemBySlugAsync(PublicMenuAnonymousAccess.PublicSiteContextType, null, "Default", "home"))
            .ShouldNotBeNull();
        menus.ItemLoads.ShouldBe(1);
    }

    [Fact]
    public async Task A_public_menu_is_empty_immediately_after_the_project_is_hidden_and_for_another_tenant()
    {
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var project = new HelpDeskProject(Guid.NewGuid(), "Support", "support", tenantId);
        project.SetIsKnowledgeBasePublic(true);
        var otherTenantProject = new HelpDeskProject(Guid.NewGuid(), "Other", "other", otherTenantId);
        otherTenantProject.SetIsKnowledgeBasePublic(true);
        var projects = new List<HelpDeskProject> { project, otherTenantProject };
        Guid? visibleTenant = tenantId;
        var repository = Substitute.For<IHelpDeskProjectRepository>();
        repository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var match = projects.FirstOrDefault(item => item.Id == call.ArgAt<Guid>(0));
                return match != null && match.TenantId == visibleTenant ? match : null;
            });

        var services = new ServiceCollection();
        services.AddSingleton<IHelpDeskProjectRepository>(repository);
        new DefaultConventionalRegistrar().AddType(services, typeof(KnowledgeBasePublicMenuContextVisibility));
        using var provider = services.BuildServiceProvider();
        var policy = provider.GetRequiredService<IPublicMenuContextVisibility>();
        policy.ShouldBeOfType<KnowledgeBasePublicMenuContextVisibility>();

        var menus = new CachingPublicMenus([policy]);
        var context = KnowledgeBaseConsts.CategoryMenuContextType;
        var name = KnowledgeBaseConsts.CategoryMenuName;

        (await menus.GetTreeAsync(context, project.Id, name)).ShouldNotBeEmpty();
        menus.TreeLoads.ShouldBe(1);

        project.SetIsKnowledgeBasePublic(false);
        (await menus.GetTreeAsync(context, project.Id, name)).ShouldBeEmpty();
        menus.TreeLoads.ShouldBe(1);

        project.SetIsKnowledgeBasePublic(true);
        (await menus.GetTreeAsync(context, project.Id, name)).ShouldNotBeEmpty();
        project.Deactivate();
        (await menus.GetTreeAsync(context, project.Id, name)).ShouldBeEmpty();

        (await menus.GetTreeAsync(context, otherTenantProject.Id, name)).ShouldBeEmpty();
        visibleTenant = otherTenantId;
        (await menus.GetTreeAsync(context, otherTenantProject.Id, name)).ShouldNotBeEmpty();
    }

    [Fact]
    public void Inactive_create_does_not_select_a_project_missing_from_the_editor_list()
    {
        var inactive = Guid.NewGuid();
        var active = Guid.NewGuid();
        KnowledgeBaseEditorProjects.SelectCreateProject([active], inactive).ShouldBe(active);
        KnowledgeBaseEditorProjects.SelectCreateProject([active], active).ShouldBe(active);
        KnowledgeBaseEditorProjects.SelectCreateProject([], inactive).ShouldBeNull();
        KnowledgeBasePublicRoutes.CreateArticle().ShouldBe("/panel/helpdesk/kb/articles/create");
        KnowledgeBasePublicRoutes.EditorSettings(inactive, projectIsInactive: true)
            .ShouldEndWith("/settings?tab=general");
        HelpDeskDisplayNumbers.FormatTemplate("{0} از {1}", 2, 5, CultureInfo.GetCultureInfo("fa"))
            .ShouldBe("۲ از ۵");
    }

    [Theory]
    [InlineData(true, false, true, false, true)]
    [InlineData(false, true, true, false, true)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, false, false, false, false)]
    [InlineData(true, true, false, true, true)]
    public void Assistant_index_refreshes_on_public_toggle_and_active_change(
        bool wasActive,
        bool isActive,
        bool knowledgeBasePublic,
        bool publicFlagChanged,
        bool expected)
    {
        HelpDeskKnowledgeBaseIndexRefresh.Required(wasActive, isActive, knowledgeBasePublic, publicFlagChanged)
            .ShouldBe(expected);
    }

    [Fact]
    public async Task Activating_or_deactivating_a_public_project_requests_an_article_reindex()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Support", "support");
        project.SetIsKnowledgeBasePublic(true);
        var service = new RecordingProjectService(project);

        await service.UpdateAsync(project.Id, new UpdateHelpDeskProjectDto
        {
            Name = project.Name,
            Slug = project.Slug,
            IsActive = false,
            StorageType = project.StorageType
        });
        service.Refreshes.ShouldBe(1);

        project.SetIsKnowledgeBasePublic(false);
        await service.UpdateAsync(project.Id, new UpdateHelpDeskProjectDto
        {
            Name = "Renamed",
            Slug = project.Slug,
            IsActive = false,
            StorageType = project.StorageType
        });
        service.Refreshes.ShouldBe(1);

        await service.SetKnowledgeBasePublicAsync(project.Id, new SetHelpDeskKnowledgeBasePublicInput
        {
            IsKnowledgeBasePublic = true
        });
        service.Refreshes.ShouldBe(2);

        await service.SetKnowledgeBasePublicAsync(project.Id, new SetHelpDeskKnowledgeBasePublicInput
        {
            IsKnowledgeBasePublic = true
        });
        service.Refreshes.ShouldBe(2);
    }

    [Fact]
    public async Task Visibility_handler_reindexes_published_articles()
    {
        var projectId = Guid.NewGuid();
        var first = new KBArticle(Guid.NewGuid(), projectId, Guid.NewGuid());
        var second = new KBArticle(Guid.NewGuid(), projectId, Guid.NewGuid());
        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetPublishedListAsync(projectId, Arg.Any<string?>(), Arg.Any<Guid?>(), false, Arg.Any<CancellationToken>())
            .Returns([first, second]);

        var rag = Substitute.For<ISufiAIRagService>();
        rag.IsAvailableAsync(Arg.Any<CancellationToken>()).Returns(true);
        rag.IndexDocumentAsync(Arg.Any<SufiAIRagIndexDocumentRequest>(), Arg.Any<CancellationToken>())
            .Returns(new SufiAIRagIndexDocumentResult());

        var resolver = Substitute.For<IKBProjectAIWorkspaceResolver>();
        resolver.ResolveRagWorkspaceAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(new KBResolvedAIWorkspace { WorkspaceName = "support-kb" });

        var refresher = new HelpDeskKnowledgeBaseVisibilityRefresher(
            articles,
            resolver,
            rag,
            new KBArticleRagIndexer(rag),
            Substitute.For<Microsoft.Extensions.Logging.ILogger<HelpDeskKnowledgeBaseVisibilityRefresher>>());

        await refresher.RefreshAsync(projectId);

        await rag.Received(1).IndexDocumentAsync(
            Arg.Is<SufiAIRagIndexDocumentRequest>(request => request.DocumentId == first.Id.ToString("D") && request.WorkspaceName == "support-kb"),
            Arg.Any<CancellationToken>());
        await rag.Received(1).IndexDocumentAsync(
            Arg.Is<SufiAIRagIndexDocumentRequest>(request => request.DocumentId == second.Id.ToString("D")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Visibility_handler_queues_refresh_and_does_not_index_in_the_save()
    {
        var projectId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var jobs = Substitute.For<IBackgroundJobManager>();
        var handler = new HelpDeskKnowledgeBaseVisibilityRagHandler(
            jobs,
            Substitute.For<Microsoft.Extensions.Logging.ILogger<HelpDeskKnowledgeBaseVisibilityRagHandler>>());

        await handler.HandleEventAsync(new HelpDeskKnowledgeBaseVisibilityChangedEto
        {
            ProjectId = projectId,
            TenantId = tenantId
        });

        await jobs.Received(1).EnqueueAsync(
            Arg.Is<HelpDeskKnowledgeBaseVisibilityRefreshJobArgs>(args =>
                args.ProjectId == projectId && args.TenantId == tenantId && args.Attempt == 1));
    }

    [Fact]
    public async Task Visibility_handler_logs_a_queue_failure_and_lets_the_save_return()
    {
        var jobs = Substitute.For<IBackgroundJobManager>();
        jobs.EnqueueAsync(Arg.Any<HelpDeskKnowledgeBaseVisibilityRefreshJobArgs>())
            .Returns<Task<string>>(_ => throw new InvalidOperationException("job store unavailable"));
        var handler = new HelpDeskKnowledgeBaseVisibilityRagHandler(
            jobs,
            Substitute.For<Microsoft.Extensions.Logging.ILogger<HelpDeskKnowledgeBaseVisibilityRagHandler>>());

        await handler.HandleEventAsync(new HelpDeskKnowledgeBaseVisibilityChangedEto
        {
            ProjectId = Guid.NewGuid()
        });
    }

    [Fact]
    public async Task Visibility_refresh_job_retries_a_failed_index()
    {
        var projectId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var refresher = FailingRefresher(projectId);
        var jobs = Substitute.For<IBackgroundJobManager>();
        jobs.EnqueueAsync(Arg.Any<HelpDeskKnowledgeBaseVisibilityRefreshJobArgs>(), delay: Arg.Any<TimeSpan?>())
            .Returns("retry");
        var tenant = Substitute.For<Volo.Abp.MultiTenancy.ICurrentTenant>();
        tenant.Change(tenantId).Returns(Substitute.For<IDisposable>());
        var job = new HelpDeskKnowledgeBaseVisibilityRefreshJob(refresher, jobs, tenant);

        await job.ExecuteAsync(new HelpDeskKnowledgeBaseVisibilityRefreshJobArgs
        {
            ProjectId = projectId,
            TenantId = tenantId,
            Attempt = 1
        });

        await jobs.Received(1).EnqueueAsync(
            Arg.Is<HelpDeskKnowledgeBaseVisibilityRefreshJobArgs>(args =>
                args.ProjectId == projectId && args.TenantId == tenantId && args.Attempt == 2),
            delay: HelpDeskKnowledgeBaseVisibilityRefreshJob.RetryDelay(1));
    }

    [Fact]
    public async Task Visibility_refresh_job_stops_after_the_last_attempt()
    {
        var projectId = Guid.NewGuid();
        var refresher = FailingRefresher(projectId);
        var jobs = Substitute.For<IBackgroundJobManager>();
        var tenant = Substitute.For<Volo.Abp.MultiTenancy.ICurrentTenant>();
        tenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        var job = new HelpDeskKnowledgeBaseVisibilityRefreshJob(refresher, jobs, tenant);

        await job.ExecuteAsync(new HelpDeskKnowledgeBaseVisibilityRefreshJobArgs
        {
            ProjectId = projectId,
            Attempt = HelpDeskKnowledgeBaseVisibilityRefreshJob.MaxAttempts
        });

        await jobs.DidNotReceive().EnqueueAsync(Arg.Any<HelpDeskKnowledgeBaseVisibilityRefreshJobArgs>());
    }

    private static HelpDeskKnowledgeBaseVisibilityRefresher FailingRefresher(Guid projectId)
    {
        var article = new KBArticle(Guid.NewGuid(), projectId, Guid.NewGuid());
        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetPublishedListAsync(projectId, Arg.Any<string?>(), Arg.Any<Guid?>(), false, Arg.Any<CancellationToken>())
            .Returns([article]);
        var rag = Substitute.For<ISufiAIRagService>();
        rag.IsAvailableAsync(Arg.Any<CancellationToken>()).Returns(true);
        rag.IndexDocumentAsync(Arg.Any<SufiAIRagIndexDocumentRequest>(), Arg.Any<CancellationToken>())
            .Returns<Task<SufiAIRagIndexDocumentResult>>(_ => throw new InvalidOperationException("index down"));
        var resolver = Substitute.For<IKBProjectAIWorkspaceResolver>();
        resolver.ResolveRagWorkspaceAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(new KBResolvedAIWorkspace { WorkspaceName = "support-kb" });
        return new HelpDeskKnowledgeBaseVisibilityRefresher(
            articles,
            resolver,
            rag,
            new KBArticleRagIndexer(rag),
            Substitute.For<Microsoft.Extensions.Logging.ILogger<HelpDeskKnowledgeBaseVisibilityRefresher>>());
    }

    [Fact]
    public void Persian_counts_use_native_digits()
    {
        HelpDeskDisplayNumbers.FormatCount(0, CultureInfo.GetCultureInfo("fa-IR")).ShouldBe("۰");
        HelpDeskDisplayNumbers.FormatCount(10, CultureInfo.GetCultureInfo("fa")).ShouldBe("۱۰");
        HelpDeskDisplayNumbers.FormatCount(10, CultureInfo.GetCultureInfo("en")).ShouldBe("10");
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void Project_list_hint_stays_hidden_after_dismiss_or_a_public_project(bool dismissed, bool anyPublic, bool expected)
    {
        HelpDeskPublicAccessHint.ShouldShow(dismissed, anyPublic).ShouldBe(expected);
    }

    [Fact]
    public void Editor_hint_distinguishes_inactive_from_not_public_and_an_unoffered_language()
    {
        KnowledgeBaseEditorVisibility.NoticeKeys(ArticleVisibility.Public, true, false, true, true)
            .ShouldBe([KnowledgeBaseEditorVisibility.ProjectInactive]);
        KnowledgeBaseEditorVisibility.NoticeKeys(ArticleVisibility.Public, true, true, false, true)
            .ShouldBe([KnowledgeBaseEditorVisibility.KnowledgeBaseNotPublic]);
        KnowledgeBaseEditorVisibility.NoticeKeys(ArticleVisibility.Public, true, true, true, false)
            .ShouldBe([KnowledgeBaseEditorVisibility.LanguageNotOffered]);
        KnowledgeBaseEditorVisibility.NoticeKeys(ArticleVisibility.Public, true, true, true, true)
            .ShouldBe([KnowledgeBaseEditorVisibility.VisibleOnSite]);
        KnowledgeBaseEditorVisibility.NoticeKeys(ArticleVisibility.Public, true, false, true, false)
            .ShouldBe([KnowledgeBaseEditorVisibility.ProjectInactive, KnowledgeBaseEditorVisibility.LanguageNotOffered]);
        KnowledgeBaseOfferedLanguages.Offers(["fa"], "fa", "de").ShouldBeFalse();
        KnowledgeBaseOfferedLanguages.Offers(["fa"], "fa", "fa").ShouldBeTrue();
    }

    [Fact]
    public void Public_links_use_the_settings_route_and_blank_targets_keep_noopener()
    {
        var projectId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        KnowledgeBasePublicRoutes.ProjectPublicAccessSettings(projectId)
            .ShouldBe($"/panel/admin/helpdesk/projects/{projectId}/settings?tab=public-access");
        KnowledgeBasePublicRoutes.CreateArticle(projectId)
            .ShouldBe($"/panel/helpdesk/kb/articles/create?projectId={projectId}");

        var settings = File.ReadAllText(FindRepoFile(
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.Blazor/Pages/Projects/ProjectSettings.razor"));
        settings.ShouldContain("@page \"/panel/admin/helpdesk/projects/{ProjectId:guid}/settings\"");
        settings.ShouldContain("scope=\"col\"");
        settings.ShouldContain("data-label=");
        settings.ShouldContain("sb-sr-only");
        settings.ShouldContain("HelpDesk:ActionsColumn");
        settings.ShouldContain("OpenLanguageLabel");
        settings.ShouldContain("AiAssignmentCountText");
        settings.ShouldContain("RagConsumersTitle");

        var editor = File.ReadAllText(FindRepoFile(
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.razor"));
        editor.ShouldContain("KnowledgeBase:OpenProjectGeneralSettings");

        var fa = File.ReadAllText(FindRepoFile(
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Domain.Shared/Localization/KnowledgeBase/fa.json"));
        fa.ShouldContain("این زبان جزو زبان‌های این پروژه نیست، پس بازدیدکننده‌ها نمی‌توانند مقاله را به این زبان ببینند.");
        fa.ShouldContain("این پروژه غیرفعال است، پس بازدیدکننده‌ها نمی‌توانند این مقاله را ببینند.");

        var button = File.ReadAllText(FindRepoFile(
            "independent-projects/sufi-blazor/src/SufiChain.SufiBlazor/Components/Actions/SbButton.razor"));
        button.ShouldContain("rel=\"@(Target == \"_blank\" ? \"noopener noreferrer\" : null)\"");
    }

    private static string FindRepoFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }

    private sealed class PublicMenuFixture
    {
        public HelpDeskProject PublicProject { get; } = new(Guid.NewGuid(), "Support", "support");
        public HelpDeskProject PrivateProject { get; } = new(Guid.NewGuid(), "Private", "private");
        public HelpDeskProject InactiveProject { get; } = new(Guid.NewGuid(), "Closed", "closed");
        public KnowledgeBasePublicMenuContextVisibility Policy { get; }

        public PublicMenuFixture()
        {
            PublicProject.SetIsKnowledgeBasePublic(true);
            InactiveProject.SetIsKnowledgeBasePublic(true);
            InactiveProject.Deactivate();
            var projects = new List<HelpDeskProject> { PublicProject, PrivateProject, InactiveProject };
            var repository = Substitute.For<IHelpDeskProjectRepository>();
            repository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => projects.FirstOrDefault(project => project.Id == call.ArgAt<Guid>(0)));
            Policy = new KnowledgeBasePublicMenuContextVisibility(repository);
        }
    }

    private sealed class CachingPublicMenus : PublicMenuAppService
    {
        private readonly Dictionary<string, List<MenuItemTreeDto>> _cache = new();

        public int TreeLoads { get; private set; }

        public CachingPublicMenus(IEnumerable<IPublicMenuContextVisibility> policies)
            : base(Substitute.For<IMenuRepository>(), null!, null!, null!, null!, policies)
        {
        }

        protected override Task<List<MenuItemTreeDto>> LoadTreeAsync(string contextType, Guid? contextId, string menuName)
        {
            TreeLoads++;
            var key = $"{contextType}:{contextId}:{menuName}";
            if (_cache.TryGetValue(key, out var cached))
            {
                return Task.FromResult(cached);
            }

            var tree = new List<MenuItemTreeDto> { new() { DisplayName = contextType } };
            _cache[key] = tree;
            return Task.FromResult(tree);
        }
    }

    private sealed class RecordingPublicMenus : PublicMenuAppService
    {
        public int TreeLoads { get; private set; }
        public int ItemLoads { get; private set; }

        public RecordingPublicMenus(IEnumerable<IPublicMenuContextVisibility> policies)
            : base(Substitute.For<IMenuRepository>(), null!, null!, null!, null!, policies)
        {
        }

        protected override Task<List<MenuItemTreeDto>> LoadTreeAsync(string contextType, Guid? contextId, string menuName)
        {
            TreeLoads++;
            return Task.FromResult(new List<MenuItemTreeDto> { new() { DisplayName = contextType } });
        }

        protected override Task<MenuItemDto?> LoadItemBySlugAsync(string contextType, Guid? contextId, string menuName, string slug)
        {
            ItemLoads++;
            return Task.FromResult<MenuItemDto?>(new MenuItemDto { DisplayName = slug });
        }
    }

    private sealed class RecordingProjectService : HelpDeskProjectAppService
    {
        public int Refreshes { get; private set; }

        public RecordingProjectService(HelpDeskProject project)
            : base(
                Repository(project),
                Substitute.For<IProjectAiWorkspaceAssignmentRepository>(),
                Substitute.For<IHelpDeskProjectAiWorkspaceAssignmentInitializer>(),
                Substitute.For<IDistributedEventBus>(),
                [],
                Microsoft.Extensions.Options.Options.Create(new AbpLocalizationOptions()),
                Substitute.For<SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage.IKBStoragePolicyChecker>(),
                Substitute.For<IHelpDeskProjectAccessGrantRepository>())
        {
        }

        protected override HelpDeskProjectUpdatedEto ToUpdatedEto(HelpDeskProject project)
        {
            return new HelpDeskProjectUpdatedEto { ProjectId = project.Id, IsActive = project.IsActive };
        }

        protected override Task PublishKnowledgeBaseIndexRefreshAsync(HelpDeskProject project)
        {
            Refreshes++;
            return Task.CompletedTask;
        }

        private static IHelpDeskProjectRepository Repository(HelpDeskProject project)
        {
            var repository = Substitute.For<IHelpDeskProjectRepository>();
            repository.GetAsync(project.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(project);
            repository.UpdateAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<HelpDeskProject>());
            return repository;
        }
    }
}
