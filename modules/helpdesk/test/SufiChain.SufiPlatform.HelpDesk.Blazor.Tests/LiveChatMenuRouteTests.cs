using System.Text.Json;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Menus;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Pages.Projects;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Localization;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// G-318: LiveChat menu URLs must match a routable <c>@page</c>.
/// The removed inboxes URL stays routable and does not remain on a menu.
/// </summary>
public class LiveChatMenuRouteTests
{
    private static readonly Regex PageDirective = new(
        @"@page\s+""(?<route>[^""]+)""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    [Fact]
    public void Operator_console_menu_url_matches_the_console_page_route()
    {
        var razorPath = FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
            Path.Combine("Pages", "Admin", "Console", "OperatorConsole.razor"));

        var routes = PageDirective.Matches(File.ReadAllText(razorPath))
            .Select(match => match.Groups["route"].Value)
            .ToList();

        routes.ShouldContain(LiveChatMenus.OperatorConsoleUrl);
    }

    [Fact]
    public void Old_inboxes_path_is_a_single_routable_page()
    {
        var razorPath = FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
            Path.Combine("Pages", "Admin", "LegacyLiveChatInboxesPage.razor"));
        var routes = PageDirective.Matches(File.ReadAllText(razorPath))
            .Select(match => match.Groups["route"].Value)
            .ToList();

        // The slash-only template collapses onto the canonical route and makes every
        // Blazor circuit fail. A catch-all keeps /inboxes/ reachable without that collision.
        routes.ShouldBe(new[]
        {
            LegacyLiveChatInboxesRoute.Path,
            LegacyLiveChatInboxesRoute.Path + "/{*Unused}"
        });
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(2L)]
    [InlineData(5L)]
    public void Zero_or_many_projects_redirect_to_the_project_list_with_a_notice(long count)
    {
        LegacyLiveChatInboxesRoute.Resolve(count, Guid.NewGuid())
            .ShouldBe(LegacyLiveChatInboxesRoute.ProjectsListWithNotice);
        LegacyLiveChatInboxesRoute.ProjectsListWithNotice.ShouldStartWith(LegacyLiveChatInboxesRoute.ProjectsPath + "?");
        LegacyLiveChatInboxesRoute.ProjectsListWithNotice.ShouldContain(
            LegacyLiveChatInboxesRoute.NoticeQueryParameter + "=" + LegacyLiveChatInboxesRoute.NoticeQueryValue);
    }

    [Fact]
    public void One_project_redirects_to_that_projects_live_chat_inboxes_section()
    {
        var projectId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var target = LegacyLiveChatInboxesRoute.Resolve(1, projectId);

        target.ShouldBe(
            ProjectSettingsSections.SettingsPath(projectId)
            + "?"
            + ProjectSettingsSections.SettingsQueryParameter
            + "="
            + ProjectSettingsSections.LiveChatInboxes);
    }

    [Fact]
    public void One_project_without_an_id_stays_on_the_project_list()
    {
        LegacyLiveChatInboxesRoute.Resolve(1, null)
            .ShouldBe(LegacyLiveChatInboxesRoute.ProjectsListWithNotice);
        LegacyLiveChatInboxesRoute.Resolve(1, Guid.Empty)
            .ShouldBe(LegacyLiveChatInboxesRoute.ProjectsListWithNotice);
    }

    [Fact]
    public void No_helpdesk_or_livechat_menu_or_link_points_at_the_old_inboxes_url()
    {
        var root = FindHelpDeskRoot();
        var leftovers = new List<string>();
        foreach (var file in EnumerateSourceFiles(root))
        {
            if (IsAllowedOldPathFile(file))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            if (text.Contains(LegacyLiveChatInboxesRoute.Path, StringComparison.Ordinal))
            {
                leftovers.Add(Path.GetRelativePath(root, file));
            }
        }

        leftovers.ShouldBeEmpty();
    }

    [Fact]
    public void Destination_still_requires_manage_inboxes_and_the_live_chat_feature()
    {
        var editor = File.ReadAllText(FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
            Path.Combine("Pages", "Admin", "LiveChatInboxEditorPage.razor")));
        editor.ShouldContain("[Authorize(Policy = LiveChatPermissions.ManageInboxes)]");

        var contributor = File.ReadAllText(FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
            Path.Combine("Projects", "LiveChatProjectSettingsTabContributor.cs")));
        contributor.ShouldContain("Id = ProjectSettingsSections.LiveChatInboxes");
        contributor.ShouldContain("Permission = LiveChatPermissions.ManageInboxes");
        contributor.ShouldContain("Feature = HelpDeskFeatures.Names.LiveChat");

        var permissions = File.ReadAllText(FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Application.Contracts",
            Path.Combine("Permissions", "LiveChatPermissionDefinitionProvider.cs")));
        var manageInboxes = permissions
            .Split('\n')
            .Single(line => line.Contains("LiveChatPermissions.ManageInboxes", StringComparison.Ordinal));
        manageInboxes.ShouldContain("RequireFeatures(HelpDeskFeatures.Names.LiveChat)");

        var legacyPage = File.ReadAllText(FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
            Path.Combine("Pages", "Admin", "LegacyLiveChatInboxesPage.razor")));
        legacyPage.ShouldContain("[Authorize(Policy = LiveChatPermissions.ManageInboxes)]");
        legacyPage.ShouldContain("[Authorize(Policy = HelpDeskPermissions.Projects.Default)]");
    }

    [Fact]
    public void Moved_notice_is_localized_in_farsi_and_english()
    {
        var fa = ReadTexts("SufiChain.SufiPlatform.HelpDesk.Domain.Shared", Path.Combine("Localization", "HelpDesk", "fa.json"));
        var en = ReadTexts("SufiChain.SufiPlatform.HelpDesk.Domain.Shared", Path.Combine("Localization", "HelpDesk", "en.json"));

        fa["HelpDesk:InboxesMovedNotice"].ShouldContain("گفت\u200cوگوی زنده");
        en["HelpDesk:InboxesMovedNotice"].ShouldBe(
            "Live chat inboxes are now in each project's settings. Open a project, then choose Live chat inboxes.");
    }

    private static bool IsAllowedOldPathFile(string file)
    {
        var name = Path.GetFileName(file);
        return name is "LegacyLiveChatInboxesRoute.cs"
            or "LegacyLiveChatInboxesPage.razor"
            or "LiveChatMenuRouteTests.cs";
    }

    private static IEnumerable<string> EnumerateSourceFiles(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                var name = Path.GetFileName(child);
                if (name is "bin" or "obj" or ".git")
                {
                    continue;
                }

                pending.Push(child);
            }

            foreach (var file in Directory.EnumerateFiles(directory))
            {
                var extension = Path.GetExtension(file);
                if (extension is ".cs" or ".razor" or ".json" or ".html" or ".js")
                {
                    yield return file;
                }
            }
        }
    }

    private static Dictionary<string, string> ReadTexts(string projectFolderName, string relativePath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FindSourceFile(projectFolderName, relativePath)));
        return document.RootElement.GetProperty("texts").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString() ?? string.Empty);
    }

    private static string FindHelpDeskRoot()
    {
        var anchor = FindSourceFile(
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor",
            Path.Combine("Menus", "LiveChatMenus.cs"));
        var directory = new DirectoryInfo(Path.GetDirectoryName(anchor)!);
        while (directory != null)
        {
            if (string.Equals(directory.Name, "helpdesk", StringComparison.OrdinalIgnoreCase)
                && Directory.Exists(Path.Combine(directory.FullName, "src")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the helpdesk root.");
    }

    private static string FindSourceFile(string projectFolderName, string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", projectFolderName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            // Test output is under test/<project>/bin/... — also try from the helpdesk root.
            candidate = Path.Combine(dir.FullName, "helpdesk", "src", projectFolderName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(
            $"Could not locate {projectFolderName}/{relativePath} from {AppContext.BaseDirectory}.");
    }
}

public class LegacyLiveChatInboxesPageTests : BunitContext
{
    private readonly IHelpDeskProjectAppService _projects = Substitute.For<IHelpDeskProjectAppService>();

    public LegacyLiveChatInboxesPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<IStringLocalizer<TicketingResource>>(new KeyLocalizer<TicketingResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(
            HelpDeskPermissions.Projects.Default,
            LiveChatPermissions.ManageInboxes));
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(_projects);
        this.AddAuthorization().SetAuthorized("admin");
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Page_sends_zero_or_many_projects_to_the_project_list(int count)
    {
        _projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(Task.FromResult(new PagedResultDto<HelpDeskProjectListDto>(
                count,
                count == 0
                    ? []
                    : [new HelpDeskProjectListDto { Id = Guid.NewGuid(), Name = "First" }])));

        Render<LegacyLiveChatInboxesPage>();

        var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();
        new Uri(navigation.Uri).PathAndQuery.ShouldBe(LegacyLiveChatInboxesRoute.ProjectsListWithNotice);
        _projects.Received(1).GetListAsync(Arg.Is<GetHelpDeskProjectsInput>(input =>
            input.SkipCount == 0 && input.MaxResultCount == 1 && input.Keyword == null));
    }

    [Fact]
    public void Page_sends_the_only_project_to_its_live_chat_inboxes_section()
    {
        var projectId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        _projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(Task.FromResult(new PagedResultDto<HelpDeskProjectListDto>(
                1,
                [new HelpDeskProjectListDto { Id = projectId, Name = "Only" }])));

        Render<LegacyLiveChatInboxesPage>();

        var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();
        new Uri(navigation.Uri).PathAndQuery.ShouldBe(LegacyLiveChatInboxesRoute.Resolve(1, projectId));
    }

    [Fact]
    public void Project_list_shows_the_moved_notice_only_for_the_compatibility_query()
    {
        _projects.GetListAsync(Arg.Any<GetHelpDeskProjectsInput>())
            .Returns(Task.FromResult(new PagedResultDto<HelpDeskProjectListDto>(0, new List<HelpDeskProjectListDto>())));
        var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();

        navigation.NavigateTo(LegacyLiveChatInboxesRoute.ProjectsPath);
        navigation.NavigateTo(navigation.GetUriWithQueryParameter(
            LegacyLiveChatInboxesRoute.NoticeQueryParameter,
            LegacyLiveChatInboxesRoute.NoticeQueryValue));
        var withNotice = Render<ProjectList>();
        withNotice.WaitForAssertion(() => withNotice.Markup.ShouldContain("HelpDesk:InboxesMovedNotice"));

        navigation.NavigateTo(navigation.GetUriWithQueryParameter(
            LegacyLiveChatInboxesRoute.NoticeQueryParameter,
            (string?)null));
        var withoutNotice = Render<ProjectList>();
        withoutNotice.WaitForAssertion(() => withoutNotice.Markup.ShouldNotContain("HelpDesk:InboxesMovedNotice"));
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public string? Title { get; set; }

        public string? Subtitle { get; set; }

        public System.Collections.ObjectModel.ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();

        public System.Collections.ObjectModel.ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();

        public object? ToolbarContent { get; set; }

        public void Reset()
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Title)));
        }
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public System.Security.Claims.ClaimsPrincipal CurrentPrincipal { get; } = new(new System.Security.Claims.ClaimsIdentity());

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(
            System.Security.Claims.ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(
            System.Security.Claims.ClaimsPrincipal user,
            object? resource,
            string policyName) =>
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
