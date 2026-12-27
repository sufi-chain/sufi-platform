using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.SufiWorks.Pages.Projects;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class ProjectListLoadTests : BunitContext
{
    public ProjectListLoadTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        var messages = Substitute.For<IUiMessageService>();
        messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(true);
        messages.InfoAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(Task.CompletedTask);
        messages.WarnAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(Task.CompletedTask);
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(Task.CompletedTask);
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>()).Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<IStringLocalizer<SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization.TicketingResource>>(new KeyLocalizer<SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization.TicketingResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(
            HelpDeskPermissions.Projects.Default,
            HelpDeskPermissions.Projects.Create));
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(false);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        this.AddAuthorization().SetAuthorized("admin");
    }

    [Fact]
    public void First_render_loads_the_project_grid_once_plus_the_public_hint()
    {
        var projects = Substitute.For<IHelpDeskProjectAppService>();
        projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(Task.FromResult(new PagedResultDto<HelpDeskProjectListDto>(0, new List<HelpDeskProjectListDto>())));
        Services.AddSingleton(projects);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectList>();

        cut.WaitForAssertion(() =>
        {
            projects.Received(1).GetListAsync(Arg.Is<GetHelpDeskProjectsInput>(input =>
                input.IsKnowledgeBasePublic == true && input.MaxResultCount == 1));
            projects.Received(1).GetListAsync(Arg.Is<GetHelpDeskProjectsInput>(input =>
                input.IsKnowledgeBasePublic != true));
        });
    }

    [Fact]
    public void ProjectList_ActivateIcon_InactiveProject_BecomesActive()
    {
        var id = Guid.NewGuid();
        var projects = Substitute.For<IHelpDeskProjectAppService>();
        projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(call => Task.FromResult(ListFor(call.Arg<GetHelpDeskProjectsInput>(), InactiveRow(id))));
        projects.GetAsync(id).Returns(new HelpDeskProjectDto
        {
            Id = id,
            Name = "Desk",
            Slug = "desk",
            Description = "notes",
            StorageType = StorageType.LocalOnly,
            IsActive = false
        });
        projects.SetActiveAsync(id, true).Returns(new HelpDeskProjectDto { Id = id, IsActive = true });
        Services.AddSingleton(projects);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectList>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("button[aria-label='Activate']")));
        cut.Find("button[aria-label='Activate']").Click();

        cut.WaitForAssertion(() => projects.Received(1).SetActiveAsync(id, true));
        projects.DidNotReceive().UpdateAsync(id, Arg.Any<UpdateHelpDeskProjectDto>());
    }

    [Fact]
    public void ProjectList_ToggleError_ShowsMessage()
    {
        var id = Guid.NewGuid();
        var projects = Substitute.For<IHelpDeskProjectAppService>();
        projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(call => Task.FromResult(ListFor(call.Arg<GetHelpDeskProjectsInput>(), InactiveRow(id))));
        projects.GetAsync(id).Returns(new HelpDeskProjectDto { Id = id, Name = "Desk", IsActive = false });
        projects.SetActiveAsync(id, true).Returns<Task<HelpDeskProjectDto>>(_ =>
            throw new BusinessException("SufiWorks:ProjectToggleFailed"));
        var informer = Substitute.For<IUserExceptionInformer>();
        informer.InformAsync(Arg.Any<UserExceptionInformerContext>()).Returns(Task.CompletedTask);
        Services.AddSingleton(projects);
        Services.AddSingleton(informer);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectList>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("button[aria-label='Activate']")));
        cut.Find("button[aria-label='Activate']").Click();

        cut.WaitForAssertion(() =>
            informer.Received(1).InformAsync(Arg.Is<UserExceptionInformerContext>(context =>
                context.Exception is BusinessException)));
    }

    [Fact]
    public async Task ProjectList_SaveTwiceQuickly_CreatesOneProject()
    {
        var projects = Substitute.For<IHelpDeskProjectAppService>();
        projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(new PagedResultDto<HelpDeskProjectListDto>(0, []));
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        projects.CreateAsync(Arg.Any<CreateHelpDeskProjectDto>()).Returns(async _ =>
        {
            entered.TrySetResult();
            await gate.Task;
            return new HelpDeskProjectDto { Name = "Desk", Slug = "qa-hdp-12" };
        });
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        Services.AddSingleton(projects);
        Services.AddSingleton(messages);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectList>();
        var model = (UpdateHelpDeskProjectDto)typeof(ProjectList)
            .GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(cut.Instance)!;
        model.Name = "Desk";
        model.Slug = "qa-hdp-12";
        var save = typeof(ProjectList).GetMethod("SaveProjectAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Task? first = null;
        await cut.InvokeAsync(() => { first = (Task)save.Invoke(cut.Instance, null)!; });
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Task? second = null;
        await cut.InvokeAsync(() => { second = (Task)save.Invoke(cut.Instance, null)!; });
        gate.TrySetResult();
        await first!;
        await second!;

        await projects.Received(1).CreateAsync(Arg.Is<CreateHelpDeskProjectDto>(input => input.Slug == "qa-hdp-12"));
    }

    [Fact]
    public void ProjectList_KbFeatureOff_NoKbColumn()
    {
        var id = Guid.NewGuid();
        var projects = Substitute.For<IHelpDeskProjectAppService>();
        projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(call => Task.FromResult(ListFor(call.Arg<GetHelpDeskProjectsInput>(), PublicRow(id))));
        Services.AddSingleton(projects);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectList>();

        cut.WaitForAssertion(() => Assert.Contains("Desk", cut.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("HelpDesk:KnowledgeBaseColumn", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("HelpDesk:KnowledgeBasePublicBadge", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("HelpDesk:OpenOnSite", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectList_KbFeatureOn_ShowsKbBadge()
    {
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(false);
        features.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBase).Returns(true);
        Services.AddSingleton(features);
        var id = Guid.NewGuid();
        var projects = Substitute.For<IHelpDeskProjectAppService>();
        projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(call => Task.FromResult(ListFor(call.Arg<GetHelpDeskProjectsInput>(), PublicRow(id))));
        Services.AddSingleton(projects);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectList>();

        cut.WaitForAssertion(() =>
            Assert.Contains("HelpDesk:KnowledgeBasePublicBadge", cut.Markup, StringComparison.Ordinal));
        Assert.Contains("HelpDesk:KnowledgeBaseColumn", cut.Markup, StringComparison.Ordinal);
    }

    private static HelpDeskProjectListDto PublicRow(Guid id) => new()
    {
        Id = id,
        Name = "Desk",
        Slug = "desk",
        IsActive = true,
        IsKnowledgeBasePublic = true,
        StorageType = StorageType.None
    };

    private static HelpDeskProjectListDto InactiveRow(Guid id) => new()
    {
        Id = id,
        Name = "Desk",
        Slug = "desk",
        IsActive = false,
        StorageType = StorageType.LocalOnly
    };

    private static PagedResultDto<HelpDeskProjectListDto> ListFor(GetHelpDeskProjectsInput input, HelpDeskProjectListDto row)
    {
        if (input.IsKnowledgeBasePublic == true)
        {
            return new PagedResultDto<HelpDeskProjectListDto>(0, new List<HelpDeskProjectListDto>());
        }

        return new PagedResultDto<HelpDeskProjectListDto>(1, new List<HelpDeskProjectListDto> { row });
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string? Title { get; set; }

        public string? Subtitle { get; set; }

        public ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();

        public ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();

        public object? ToolbarContent { get; set; }

        public void Reset()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => KeyLocalizer.Instance;

        public IStringLocalizer Create(string baseName, string location) => KeyLocalizer.Instance;
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public static readonly KeyLocalizer Instance = new();

        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;

        public Guid? Id => null;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null) => new Noop();

        private sealed class Noop : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
