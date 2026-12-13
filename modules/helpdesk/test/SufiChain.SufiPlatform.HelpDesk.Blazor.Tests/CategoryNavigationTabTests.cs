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
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Components.ProjectSettings;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.Menus.Permissions;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.BlockUi;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Notifications;
using SufiChain.SufiPlatform.UI.Progression;
using SufiChain.SufiPlatform.UI.Users;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class CategoryNavigationTabTests : BunitContext
{
    private readonly Guid _projectId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private readonly Guid _menuId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private readonly Guid _rootItemId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private readonly IMenuAppService _menus = Substitute.For<IMenuAppService>();
    private readonly IMenuItemAppService _menuItems = Substitute.For<IMenuItemAppService>();
    private readonly IUiMessageService _messages = Substitute.For<IUiMessageService>();
    private IRenderedComponent<CascadingValue<ProjectSettingsSectionActions>>? _cut;

    public CategoryNavigationTabTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton<ICurrentUserAccessor>(Substitute.For<ICurrentUserAccessor>());
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(MenusPermissions.Menus.ManageItems));
        Services.AddSingleton(_messages);
        Services.AddSingleton(Substitute.For<IUiNotificationService>());
        Services.AddSingleton(Substitute.For<IAlertManager>());
        Services.AddSingleton(Substitute.For<IBlockUiService>());
        Services.AddSingleton(Substitute.For<IUiPageProgressService>());
        Services.AddSingleton(Substitute.For<IUserExceptionInformer>());
        Services.AddSingleton(_menus);
        Services.AddSingleton(_menuItems);

        _menus.GetByNameAsync(
                KnowledgeBaseConsts.CategoryMenuContextType,
                _projectId,
                KnowledgeBaseConsts.CategoryMenuName)
            .Returns(new MenuDto
            {
                Id = _menuId,
                ContextType = KnowledgeBaseConsts.CategoryMenuContextType,
                ContextId = _projectId,
                Name = KnowledgeBaseConsts.CategoryMenuName,
                DisplayName = "Menu"
            });

        _messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(true);
    }

    [Fact]
    public void InvokeAdd_opens_the_dialog_with_DisplayName()
    {
        _menuItems.GetTreeAsync(Arg.Any<GetMenuTreeInput>()).Returns([]);
        var actions = new ProjectSettingsSectionActions();
        RenderTab(actions, withItems: false);

        actions.InvokeAdd(ProjectSettingsSections.Menu);

        WaitForDialogOpen();
        Assert.Contains("DisplayName", FindTab().Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Row_add_sets_the_parent_id_and_opens_the_dialog()
    {
        SeedTree();
        var cut = RenderTab(new ProjectSettingsSectionActions(), withItems: true);

        cut.Find($"button[aria-label='KnowledgeBase:AddChildMenuItem']").Click();

        WaitForDialogOpen();
        Assert.Equal(_rootItemId.ToString(), ReadPrivate<string>("_parentId"));
        Assert.True(ReadPrivate<bool>("_dialogOpen"));
    }

    [Fact]
    public void Edit_opens_the_dialog_with_the_item()
    {
        SeedTree();
        var stored = new MenuItemDto
        {
            Id = _rootItemId,
            MenuId = _menuId,
            Name = "Category",
            DisplayName = "Stored root name",
            Slug = "root",
            Kind = MenuItemKind.Container,
            DisplayType = MenuItemDisplayType.Category,
            IsActive = true,
            IsVisible = true
        };
        _menuItems.GetAsync(_rootItemId).Returns(stored);

        var cut = RenderTab(new ProjectSettingsSectionActions(), withItems: true);
        cut.Find("button[aria-label='Edit']").Click();

        WaitForDialogOpen();
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(_rootItemId, ReadPrivate<Guid?>("_editingItemId"));
            Assert.Equal("Stored root name", ReadPrivate<CreateMenuItemDto>("_model").DisplayName);
            Assert.True(ReadPrivate<bool>("_dialogOpen"));
        });
    }

    [Fact]
    public void Edit_of_an_old_item_never_shows_the_literal_placeholder()
    {
        SeedTree();
        _menuItems.GetAsync(_rootItemId).Returns(new MenuItemDto
        {
            Id = _rootItemId,
            MenuId = _menuId,
            Name = KnowledgeBaseConsts.CategoryMenuItemName,
            DisplayName = "_literalDisplayName",
            Slug = "root",
            Kind = MenuItemKind.Container,
            DisplayType = MenuItemDisplayType.Category,
            IsActive = true,
            IsVisible = true
        });
        var cut = RenderTab(new ProjectSettingsSectionActions(), withItems: true);

        cut.Find("button[aria-label='Edit']").Click();
        WaitForDialogOpen();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Root item", ReadPrivate<CreateMenuItemDto>("_model").DisplayName);
            Assert.DoesNotContain("_literalDisplayName", FindTab().Markup, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("Stored", "Rendered", "Category", "Stored")]
    [InlineData("_literalDisplayName", "Rendered", "Category", "Rendered")]
    [InlineData("_literalDisplayName", "_literalDisplayName", "Old name", "Old name")]
    [InlineData("_literalDisplayName", null, "Category", "")]
    [InlineData(null, null, null, "")]
    public void ResolveEditableDisplayName_skips_placeholders(string? stored, string? rendered, string? name, string expected)
    {
        Assert.Equal(expected, CategoryNavigationTab.ResolveEditableDisplayName(stored, rendered, name));
    }

    [Fact]
    public void Add_after_a_discarded_edit_starts_empty()
    {
        SeedTree();
        _menuItems.GetAsync(_rootItemId).Returns(new MenuItemDto
        {
            Id = _rootItemId,
            MenuId = _menuId,
            Name = "Category",
            DisplayName = "Stored root name",
            Slug = "root",
            Kind = MenuItemKind.Container,
            DisplayType = MenuItemDisplayType.Category,
            IsActive = true,
            IsVisible = true
        });
        var actions = new ProjectSettingsSectionActions();
        var cut = RenderTab(actions, withItems: true);
        cut.Find("button[aria-label='Edit']").Click();
        WaitForDialogOpen();
        cut.WaitForAssertion(() => Assert.Equal("Stored root name", ReadPrivate<CreateMenuItemDto>("_model").DisplayName));
        var editSession = ReadPrivate<int>("_dialogSession");
        ReadPrivate<CreateMenuItemDto>("_model").Description = "discarded text";
        FindTab().Render();
        cut.FindAll("button").First(b => b.TextContent.Contains("Cancel", StringComparison.Ordinal)).Click();
        cut.WaitForAssertion(() => Assert.False(ReadPrivate<bool>("_dialogOpen")));

        actions.InvokeAdd(ProjectSettingsSections.Menu);
        WaitForDialogOpen();

        cut.WaitForAssertion(() =>
        {
            var model = ReadPrivate<CreateMenuItemDto>("_model");
            Assert.Null(ReadPrivate<Guid?>("_editingItemId"));
            Assert.True(string.IsNullOrEmpty(model.DisplayName));
            Assert.Null(model.Description);
            Assert.True(ReadPrivate<int>("_dialogSession") > editSession);
            Assert.DoesNotContain("discarded text", FindTab().Markup, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("_literalDisplayName")]
    [InlineData("_localizationKey")]
    [InlineData("_localizationResourceName")]
    public void Category_labels_never_show_editor_placeholders(string placeholder)
    {
        // sufi-chain#457: tree and breadcrumb labels fall back to the slug instead of the editor placeholder.
        Assert.True(KnowledgeBaseCategoryLabels.IsEditorPlaceholder(placeholder));
        Assert.Equal("Getting Started", KnowledgeBaseCategoryLabels.Resolve(placeholder, "getting-started"));
        Assert.Equal("Getting Started", KnowledgeBaseCategoryLabels.ResolveEditable(placeholder, null, "fa-IR", placeholder, "getting-started"));
        Assert.Equal("Typed", KnowledgeBaseCategoryLabels.ResolveEditable("Typed", null, "fa", placeholder, "getting-started"));
    }

    [Fact]
    public void Editable_label_prefers_the_current_culture_translation()
    {
        var names = new Dictionary<string, string> { ["en"] = "Guides", ["fa"] = "راهنماها" };

        Assert.Equal("راهنماها", KnowledgeBaseCategoryLabels.ResolveEditable("_literalDisplayName", names, "fa-IR", "Guides", "guides"));
        Assert.Equal("Guides", KnowledgeBaseCategoryLabels.ResolveEditable("_literalDisplayName", names, "en", "x", "guides"));
    }

    [Fact]
    public void Dirty_cancel_asks_to_discard()
    {
        _menuItems.GetTreeAsync(Arg.Any<GetMenuTreeInput>()).Returns([]);
        var actions = new ProjectSettingsSectionActions();
        var cut = RenderTab(actions, withItems: false);

        actions.InvokeAdd(ProjectSettingsSections.Menu);
        WaitForDialogOpen();

        var model = ReadPrivate<CreateMenuItemDto>("_model");
        model.DisplayName = "typed name";
        FindTab().Render();

        cut.FindAll("button").First(b => b.TextContent.Contains("Cancel", StringComparison.Ordinal)).Click();

        _messages.Received().ConfirmAsync(
            Arg.Is<string>(m => m.Contains("DiscardUnsavedChanges", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void Clean_cancel_closes_without_confirm()
    {
        _menuItems.GetTreeAsync(Arg.Any<GetMenuTreeInput>()).Returns([]);
        var actions = new ProjectSettingsSectionActions();
        var cut = RenderTab(actions, withItems: false);

        actions.InvokeAdd(ProjectSettingsSections.Menu);
        WaitForDialogOpen();

        cut.FindAll("button").First(b => b.TextContent.Contains("Cancel", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() => Assert.False(ReadPrivate<bool>("_dialogOpen")));
        _messages.DidNotReceive().ConfirmAsync(
            Arg.Any<string>(),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void Empty_state_has_no_primary_add_when_section_actions_exist()
    {
        _menuItems.GetTreeAsync(Arg.Any<GetMenuTreeInput>()).Returns([]);
        var cut = RenderTab(new ProjectSettingsSectionActions(), withItems: false);

        cut.WaitForAssertion(() =>
        {
            Assert.False(ReadPrivate<bool>("_dialogOpen"));
            var emptyState = cut.Find(".sb-empty-state");
            Assert.DoesNotContain("KnowledgeBase:CreateMenuItem", emptyState.TextContent, StringComparison.Ordinal);
            // Header Add is also suppressed when SectionActions owns the save-bar action.
            var headerAdds = cut.FindAll(".kb-project-menu button")
                .Where(b => b.TextContent.Contains("KnowledgeBase:CreateMenuItem", StringComparison.Ordinal))
                .ToList();
            Assert.Empty(headerAdds);
        });
    }

    private IRenderedComponent<CategoryNavigationTab> FindTab() =>
        (_cut ?? throw new InvalidOperationException("Tab has not been rendered."))
            .FindComponent<CategoryNavigationTab>();

    private IRenderedComponent<CascadingValue<ProjectSettingsSectionActions>> RenderTab(
        ProjectSettingsSectionActions actions,
        bool withItems)
    {
        if (withItems)
        {
            SeedTree();
        }

        _cut = Render<CascadingValue<ProjectSettingsSectionActions>>(parameters => parameters
            .Add(p => p.Value, actions)
            .Add(p => p.IsFixed, true)
            .AddChildContent<CategoryNavigationTab>(child => child.Add(t => t.ProjectId, _projectId)));
        return _cut;
    }

    private void SeedTree()
    {
        _menuItems.GetTreeAsync(Arg.Any<GetMenuTreeInput>()).Returns(
        [
            new MenuItemTreeDto
            {
                Id = _rootItemId,
                MenuId = _menuId,
                Name = "Category",
                DisplayName = "Root item",
                Slug = "root",
                Kind = MenuItemKind.Container,
                DisplayType = MenuItemDisplayType.Category,
                IsActive = true,
                IsVisible = true
            }
        ]);
    }

    private void WaitForDialogOpen()
    {
        FindTab().WaitForAssertion(() => Assert.True(ReadPrivate<bool>("_dialogOpen")));
    }

    private T ReadPrivate<T>(string fieldName)
    {
        var tab = FindTab().Instance;
        var field = typeof(CategoryNavigationTab).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Field {fieldName} was not found.");
        return (T)field.GetValue(tab)!;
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
