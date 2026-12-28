using System.Collections.ObjectModel;
using System.ComponentModel;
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
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.Pages.Projects;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class ProjectSettingsPageTests : BunitContext
{
    private readonly PageLayoutStub _layout = new();

    public ProjectSettingsPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        var messages = Substitute.For<SufiChain.SufiPlatform.UI.Messages.IUiMessageService>();
        messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<SufiChain.SufiPlatform.UI.Messages.UiMessageOptions>?>()).Returns(true);
        messages.InfoAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<SufiChain.SufiPlatform.UI.Messages.UiMessageOptions>?>()).Returns(Task.CompletedTask);
        messages.WarnAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<SufiChain.SufiPlatform.UI.Messages.UiMessageOptions>?>()).Returns(Task.CompletedTask);
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<SufiChain.SufiPlatform.UI.Messages.UiMessageOptions>?>()).Returns(Task.CompletedTask);
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<SufiChain.SufiPlatform.UI.Messages.UiMessageOptions>?>()).Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(
            HelpDeskPermissions.Projects.Edit,
            HelpDeskPermissions.Projects.ManageLanguages));
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(_layout);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(false);
        features.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(Substitute.For<IHelpDeskProjectAppService>());
        var projectAccess = Substitute.For<IHelpDeskProjectAccessAppService>();
        projectAccess.GetListAsync(Arg.Any<Guid>()).Returns([]);
        Services.AddSingleton(projectAccess);
        Services.AddSingleton(Substitute.For<IHelpDeskProjectAiWorkspaceAssignmentAppService>());
        Services.AddSingleton(Substitute.For<IHooshvareRagProjectBindingAppService>());
    }

    [Fact]
    public void The_settings_page_renders_the_rail_a_switch_and_a_mirrored_back_arrow()
    {
        var projectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var projects = Substitute.For<IKBProjectAppService>();
        projects.GetAsync(projectId).Returns(new KBProjectDto
        {
            Id = projectId,
            Name = "North desk",
            Slug = "north",
            Description = "A desk",
            DefaultLanguage = "fa",
            IsActive = true,
            StorageType = StorageType.None,
            Languages =
            [
                new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" }
            ]
        });
        Services.AddSingleton(projects);

        var articles = Substitute.For<IKBArticleAppService>();
        articles.GetPublicVisibilitySummaryAsync(projectId).Returns(new KnowledgeBasePublicVisibilitySummaryDto());
        Services.AddSingleton(articles);

        var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"http://localhost/panel/admin/works/projects/{projectId:D}/settings");
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectSettings>(parameters => parameters.Add(component => component.ProjectId, projectId));

        cut.WaitForAssertion(() =>
        {
            cut.Find(".sb-settings-rail [data-section-id='general']");
            cut.Find(".sb-settings-rail [data-section-id='public-access']");
            cut.Find(".sb-settings-rail [data-section-id='access']");
            cut.Find(".sb-settings-rail [data-section-id='languages']");
            cut.Find(".sb-settings-rail [data-section-id='ai-workspaces']");
            cut.Find("input[role='switch']");
            Assert.Empty(cut.FindAll("h4"));
            cut.Find("h2.sb-settings-savebar__title");
        });

        var toolbar = Render((RenderFragment)_layout.ToolbarContent!);
        toolbar.Find(".sb-icon--mirror");
    }

    [Fact]
    public void ProjectSettings_LoadedInactive_BadgeAndSwitchBothOff()
    {
        var cut = RenderProject(isActive: false);

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Inactive", cut.FindAll(".sb-badge")[0].TextContent.Trim());
            Assert.Equal("false", cut.Find("input[role='switch']").GetAttribute("aria-checked"));
            Assert.DoesNotContain("HelpDesk:ActiveChangeUnsaved", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ProjectSettings_LoadedActive_BadgeAndSwitchBothOn()
    {
        var cut = RenderProject(isActive: true);

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Active", cut.FindAll(".sb-badge")[0].TextContent.Trim());
            Assert.Equal("true", cut.Find("input[role='switch']").GetAttribute("aria-checked"));
            Assert.DoesNotContain("HelpDesk:ActiveChangeUnsaved", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ProjectSettings_ToggleThenSwitchTab_ShowsUnsavedState()
    {
        var cut = RenderProject(isActive: true);

        cut.WaitForAssertion(() => cut.Find("input[role='switch']"));
        cut.Find("input[role='switch']").Change(false);

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Active", cut.FindAll(".sb-badge")[0].TextContent.Trim());
            Assert.Equal("false", cut.Find("input[role='switch']").GetAttribute("aria-checked"));
            Assert.Contains("HelpDesk:ActiveChangeUnsaved", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find(".sb-settings-rail [data-section-id='public-access']").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Active", cut.FindAll(".sb-badge")[0].TextContent.Trim());
            Assert.Contains("HelpDesk:ActiveChangeUnsaved", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("/panel/admin/works/projects/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/kb-settings")]
    [InlineData("/panel/admin/works/kb/projects/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/categories")]
    [InlineData("/panel/admin/works/projects/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/settings?tab=public-access")]
    public async Task Legacy_settings_routes_load_after_the_deferred_redirect(string legacyPath)
    {
        var projectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var projects = Substitute.For<IKBProjectAppService>();
        projects.GetAsync(projectId).Returns(new KBProjectDto
        {
            Id = projectId,
            Name = "North desk",
            Slug = "north",
            DefaultLanguage = "fa",
            IsActive = true,
            StorageType = StorageType.None,
            Languages = [new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" }]
        });
        Services.AddSingleton(projects);
        var articles = Substitute.For<IKBArticleAppService>();
        articles.GetPublicVisibilitySummaryAsync(projectId).Returns(new KnowledgeBasePublicVisibilitySummaryDto());
        Services.AddSingleton(articles);
        var navigation = new DeferredNavigationManager("http://localhost" + legacyPath);
        Services.AddSingleton<NavigationManager>(navigation);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ProjectSettings>(parameters => parameters.Add(component => component.ProjectId, projectId));
        await projects.DidNotReceive().GetAsync(projectId);

        await cut.InvokeAsync(navigation.Complete);

        Assert.Contains($"/panel/admin/works/projects/{projectId:D}/settings", navigation.Uri, StringComparison.Ordinal);
        cut.WaitForAssertion(() => cut.Find(".sb-settings-rail [data-section-id='general']"));
        await projects.Received(1).GetAsync(projectId);
    }

    private sealed class DeferredNavigationManager : NavigationManager
    {
        private string? _pending;

        public DeferredNavigationManager(string uri) => Initialize("http://localhost/", uri);

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            _pending = ToAbsoluteUri(uri).ToString();

        protected override void SetNavigationLockState(bool value)
        {
        }

        public void Complete()
        {
            Uri = _pending!;
            NotifyLocationChanged(isInterceptedLink: false);
        }
    }

    private IRenderedComponent<ProjectSettings> RenderProject(bool isActive)
    {
        var projectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var projects = Substitute.For<IKBProjectAppService>();
        projects.GetAsync(projectId).Returns(new KBProjectDto
        {
            Id = projectId,
            Name = "North desk",
            Slug = "north",
            DefaultLanguage = "fa",
            IsActive = isActive,
            StorageType = StorageType.None,
            Languages =
            [
                new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" }
            ]
        });
        Services.AddSingleton(projects);
        var articles = Substitute.For<IKBArticleAppService>();
        articles.GetPublicVisibilitySummaryAsync(projectId).Returns(new KnowledgeBasePublicVisibilitySummaryDto());
        Services.AddSingleton(articles);
        var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"http://localhost/panel/admin/works/projects/{projectId:D}/settings");
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        return Render<ProjectSettings>(parameters => parameters.Add(component => component.ProjectId, projectId));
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
