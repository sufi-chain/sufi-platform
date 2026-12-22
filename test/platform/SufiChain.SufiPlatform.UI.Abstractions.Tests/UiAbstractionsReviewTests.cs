using Shouldly;
using SufiChain.SufiPlatform.UI.Abstractions.Account;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.Bundling;
using SufiChain.SufiPlatform.UI.Extensibility.EntityActions;
using SufiChain.SufiPlatform.UI.Extensibility.TableColumns;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.LayoutHooks;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiPlatform.UI.Theming;
using SufiChain.SufiPlatform.UI.Toolbars;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Abstractions.Tests;

public class UiAbstractionsReviewTests
{
    [Fact]
    public void Menu_and_item_reject_blank_names()
    {
        Should.Throw<ArgumentException>(() => new ApplicationMenu(" "));
        Should.Throw<ArgumentException>(() => new ApplicationMenuItem("users", " "));
        var menu = new ApplicationMenu("Main");
        Should.Throw<ArgumentException>(() => menu.DisplayName = "");
    }

    [Fact]
    public void Normalize_sorts_children_removes_empty_leaves_and_keeps_dividers()
    {
        var menu = new ApplicationMenu("Main");
        var parent = new ApplicationMenuItem("admin", "Administration", order: 20);
        parent.AddItem(new ApplicationMenuItem("later", "Later", "/later", order: 20));
        parent.AddItem(new ApplicationMenuItem("empty", "Empty", order: 5));
        parent.AddItem(new ApplicationMenuItem("first", "First", "/first", order: 1));
        parent.AddItem(new ApplicationMenuItem("div", "Divider", order: 10).AsDivider());
        menu.AddItem(parent);
        menu.AddItem(new ApplicationMenuItem("home", "Home", "/", order: 1));
        menu.AddItem(new ApplicationMenuItem("orphan", "Orphan", order: 2));

        menu.Items.Normalize();

        menu.Items.Select(item => item.Name).ShouldBe(new[] { "home", "admin" });
        parent.Items.Select(item => item.Name).ShouldBe(new[] { "first", "div", "later" });
        parent.Items.ShouldNotContain(item => item.Name == "empty");
        parent.Items.Single(item => item.Name == "div").IsDivider().ShouldBeTrue();
    }

    [Fact]
    public void Menu_extensions_create_standard_groups_and_find_nested_items()
    {
        var menu = new ApplicationMenu("Main");
        var administration = menu.GetAdministration();
        administration.AddItem(new ApplicationMenuItem("users", "Users", "/users"));
        menu.GetPortal();
        menu.GetDemo();

        menu.GetAdministration().ShouldBeSameAs(administration);
        menu.GetMenuItem("users")!.Url.ShouldBe("/users");
        menu.SetSubItemOrder("home", 3);
        menu.Items.Select(item => item.Name).ShouldContain("Portal");
        menu.Items.Select(item => item.Name).ShouldContain("Demo");
    }

    [Fact]
    public void Permission_and_feature_custom_data_round_trip()
    {
        var item = new ApplicationMenuItem("kb", "Knowledge", "/kb")
            .RequirePermissions("HelpDesk.Read")
            .RequireAuthenticated()
            .RequireFeatures("HelpDesk.KnowledgeBase");

        item.GetRequiredPermissions().ShouldBe(new[] { "HelpDesk.Read" });
        item.HasRequiredPermissions().ShouldBeTrue();
        item.IsAuthenticationRequired().ShouldBeTrue();
        item.GetRequiredFeatures().ShouldBe(new[] { "HelpDesk.KnowledgeBase" });
        item.HasRequiredFeatures().ShouldBeTrue();
    }

    [Fact]
    public void Breadcrumb_composer_keeps_the_record_name_last_and_clears_its_url()
    {
        var menu = new[]
        {
            new BreadcrumbItem("Administration"),
            new BreadcrumbItem("Users", "/users")
        };

        var trail = BreadcrumbTrailComposer.Compose(
            menu,
            "Edit user",
            [new BreadcrumbItem("ada")]);

        trail.Select(item => item.Text).ShouldBe(new[] { "Administration", "Users", "ada" });
        trail[1].Url.ShouldBe("/users");
        trail[^1].Url.ShouldBeNull();
        Should.Throw<ArgumentNullException>(() => new BreadcrumbItem(null!));
    }

    [Fact]
    public void Page_trail_helpers_ignore_blank_names()
    {
        IPageTrail trail = new StubPageTrail();
        trail.SetEntity("  ");
        trail.ExtraCrumbs.ShouldBeNull();

        trail.SetEntity(" ada ", "/users/1");
        trail.ExtraCrumbs!.ShouldHaveSingleItem().Text.ShouldBe("ada");

        trail.SetTail(new BreadcrumbItem(" "), new BreadcrumbItem("Models"));
        trail.ExtraCrumbs!.ShouldHaveSingleItem().Text.ShouldBe("Models");
    }

    [Fact]
    public void Bundle_configuration_rejects_blank_names_and_returns_empty_for_unknown()
    {
        var bundles = new BundleConfiguration();
        Should.Throw<ArgumentException>(() => bundles.Add(" ", "/app.css"));
        Should.Throw<ArgumentException>(() => bundles.Add("global", " "));
        bundles.Add("global", "/app.css");
        bundles.GetFiles("global").ShouldBe(new[] { "/app.css" });
        bundles.GetFiles("missing").ShouldBeEmpty();
        bundles.GetFiles(" ").ShouldBeEmpty();
    }

    [Fact]
    public void Theme_dictionary_rejects_duplicates_and_non_theme_types()
    {
        var themes = new ThemeDictionary();
        themes.Add<StubTheme>().Name.ShouldBe("Stub");
        Should.Throw<InvalidOperationException>(() => themes.Add<StubTheme>());
        Should.Throw<ArgumentException>(() => new ThemeInfo(typeof(string)));
        Should.Throw<ArgumentNullException>(() => new ThemeInfo(null!));
    }

    [Fact]
    public void Theme_layout_helpers_preserve_a_missing_layout()
    {
        ITheme theme = new StubTheme();
        theme.GetApplicationLayout().ShouldBe(typeof(StubTheme));
        theme.GetAccountLayout(fallbackToDefault: false).ShouldBeNull();
        theme.GetPublicLayout(fallbackToDefault: false).ShouldBeNull();
        theme.GetEmptyLayout(fallbackToDefault: false).ShouldBeNull();
    }

    [Fact]
    public void Router_assembly_list_skips_duplicates()
    {
        var list = new RouterAssemblyList();
        var assembly = typeof(UiAbstractionsReviewTests).Assembly;
        list.Add(assembly);
        list.Add(assembly);
        list.AddRange([assembly]);
        list.Count.ShouldBe(1);
    }

    [Fact]
    public void Entity_actions_and_table_columns_create_lists_per_type()
    {
        var actions = new EntityActionDictionary();
        actions.AddAction<string>(new EntityAction { Text = "Edit" });
        actions.Get<string>().ShouldHaveSingleItem().Text.ShouldBe("Edit");
        actions.Get<int>().ShouldBeEmpty();

        var columns = new TableColumnDictionary();
        columns.AddColumn<string>(new TableColumn { Title = "Name" });
        columns.Get(typeof(string)).ShouldHaveSingleItem().Title.ShouldBe("Name");
    }

    [Fact]
    public void Layout_hooks_and_toolbar_reject_null_types()
    {
        Should.Throw<ArgumentNullException>(() => new LayoutHookInfo(null!));
        Should.Throw<ArgumentNullException>(() => new ToolbarItem(null!));
        Should.Throw<ArgumentNullException>(() => new Toolbar(null!));
        Should.Throw<ArgumentNullException>(() => new AlertInfo(AlertType.Info, null!));

        var options = new LayoutHookOptions();
        options.Add<StubTheme>(SufiChain.SufiPlatform.UI.LayoutHooks.LayoutHooks.Body.First, StandardLayouts.Application);
        options.Hooks[SufiChain.SufiPlatform.UI.LayoutHooks.LayoutHooks.Body.First].ShouldHaveSingleItem().Layout.ShouldBe(StandardLayouts.Application);
    }

    [Fact]
    public async Task Null_phone_confirmation_store_is_unsupported()
    {
        var store = new NullPhoneConfirmationSessionStore();
        store.IsSupported.ShouldBeFalse();
        await Should.ThrowAsync<InvalidOperationException>(() => store.CreateAsync(Guid.NewGuid()));
        (await store.FindUserIdAsync("token")).ShouldBeNull();
        await store.RevokeAsync("token");
    }

    [ThemeName("Stub")]
    private sealed class StubTheme : ITheme
    {
        public Type? GetLayout(string name, bool fallbackToDefault = true)
        {
            if (name == StandardLayouts.Application || fallbackToDefault)
            {
                return typeof(StubTheme);
            }

            return null;
        }

        public string? GetLayoutPath(string name, bool fallbackToDefault = true) => null;
    }

    private sealed class StubPageTrail : IPageTrail
    {
        public IReadOnlyList<BreadcrumbItem>? ExtraCrumbs { get; set; }
    }
}
