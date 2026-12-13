using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Search;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class ArticleBulkArchiveTests : BunitContext
{
    private readonly IKBArticleAppService _articles = Substitute.For<IKBArticleAppService>();
    private readonly IUiMessageService _messages = Substitute.For<IUiMessageService>();

    public ArticleBulkArchiveTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, CountingLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new CountingLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        this.AddAuthorization().SetAuthorized("admin");
        var authorization = new GrantingAuthorizationService(
            KnowledgeBasePermissions.Articles.Default,
            KnowledgeBasePermissions.Articles.Create,
            KnowledgeBasePermissions.Articles.Edit,
            KnowledgeBasePermissions.Articles.Delete,
            KnowledgeBasePermissions.Articles.Publish,
            KnowledgeBasePermissions.Projects.Default);
        Services.AddSingleton<IAuthorizationService>(authorization);
        Services.AddSingleton<IAbpAuthorizationService>(authorization);
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(false);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        _articles.GetListAsync(Arg.Any<GetKBArticlesInput>())
            .Returns(new PagedResultDto<KBArticleListDto>(0, new List<KBArticleListDto>()));
        Services.AddSingleton(_articles);
        var projects = Substitute.For<IKBProjectAppService>();
        projects.GetListAsync(Arg.Any<GetKBProjectsInput>())
            .Returns(new PagedResultDto<KBProjectListDto>(0, new List<KBProjectListDto>()));
        Services.AddSingleton(projects);
        Services.AddSingleton(Substitute.For<IKBSearchAppService>());
        Services.AddSingleton(_messages);
    }

    [Fact]
    public async Task BulkArchive_Cancel_ArchivesNothing()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(false);
        var cut = Rendered();
        var articleId = Select(cut);

        await InvokeBulkArchiveAsync(cut);

        await _articles.DidNotReceive().ArchiveAsync(articleId);
    }

    [Fact]
    public async Task BulkArchive_Confirm_ArchivesSelected()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(true);
        var cut = Rendered();
        var articleId = Select(cut);

        await InvokeBulkArchiveAsync(cut);

        await _articles.Received(1).ArchiveAsync(articleId);
    }

    [Fact]
    public async Task BulkArchive_ConfirmText_ShowsCount()
    {
        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(false);
        var cut = Rendered();
        Select(cut);
        Select(cut);

        await InvokeBulkArchiveAsync(cut);

        await _messages.Received(1).ConfirmAsync(
            Arg.Is<string>(text => text.Contains("KnowledgeBase:ConfirmBulkArchive", StringComparison.Ordinal) && text.Contains('2')),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    private static Guid Select(IRenderedComponent<ArticleList> cut)
    {
        var id = Guid.NewGuid();
        var field = typeof(ArticleList).GetField("_selectedArticleIds", BindingFlags.Instance | BindingFlags.NonPublic);
        var selected = (HashSet<Guid>)field!.GetValue(cut.Instance)!;
        selected.Add(id);
        return id;
    }

    private static async Task InvokeBulkArchiveAsync(IRenderedComponent<ArticleList> cut)
    {
        var method = typeof(ArticleList).GetMethod("BulkArchiveAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        await (Task)method!.Invoke(cut.Instance, null)!;
    }

    private IRenderedComponent<ArticleList> Rendered()
    {
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        return Render<ArticleList>();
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

    private sealed class CountingLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => CountingLocalizer.Instance;

        public IStringLocalizer Create(string baseName, string location) => CountingLocalizer.Instance;
    }

    private sealed class CountingLocalizer : IStringLocalizer
    {
        public static readonly CountingLocalizer Instance = new();

        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name + ":" + string.Join(",", arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class CountingLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name + ":" + string.Join(",", arguments), resourceNotFound: false);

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
