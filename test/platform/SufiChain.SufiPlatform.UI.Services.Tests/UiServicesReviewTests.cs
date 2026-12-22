using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.Authorization;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Services.Alerts;
using SufiChain.SufiPlatform.UI.Services.Authorization;
using SufiChain.SufiPlatform.UI.Services.DependencyInjection;
using SufiChain.SufiPlatform.UI.Services.Layout;
using SufiChain.SufiPlatform.UI.Services.Localization;
using SufiChain.SufiPlatform.UI.Services.Navigation;
using SufiChain.SufiPlatform.UI.Services.Theming;
using SufiChain.SufiPlatform.UI.Theming;
using SufiChain.SufiPlatform.UI.Users;
using Volo.Abp.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Services.Tests;

public class UiServicesReviewTests
{
    [Fact]
    public async Task Menu_manager_keeps_dividers_and_hides_denied_items()
    {
        var contributor = new TestMenuContributor(menu =>
        {
            var admin = new ApplicationMenuItem("admin", "Administration", order: 20);
            admin.AddItem(new ApplicationMenuItem("users", "Users", "/users", requiredPermissionName: "Users"));
            admin.AddItem(new ApplicationMenuItem("div", "Divider", order: 10).AsDivider());
            admin.AddItem(new ApplicationMenuItem("roles", "Roles", "/roles", requiredPermissionName: "Roles"));
            menu.AddItem(admin);
            menu.AddItem(new ApplicationMenuItem("secret", "Secret", "/secret", requiredPermissionName: "Secret"));
        });

        var manager = CreateMenuManager(contributor, new DenyPermissionChecker("Secret", "Roles"), new TestCurrentUser(Guid.NewGuid()));
        var menu = await manager.GetMainMenuAsync();

        menu.Items.ShouldNotContain(item => item.Name == "secret");
        var admin = menu.Items.Single(item => item.Name == "admin");
        admin.Items.Select(item => item.Name).ShouldBe(new[] { "div", "users" });
        admin.Items.Single(item => item.Name == "div").IsDivider().ShouldBeTrue();
    }

    [Fact]
    public async Task Always_allow_permission_checker_accepts_duplicate_names()
    {
        var checker = new AlwaysAllowPermissionChecker();
        var result = await checker.IsGrantedAsync(["Users", "Users", "Roles"]);
        result.Count.ShouldBe(2);
        result["Users"].ShouldBeTrue();
        result["Roles"].ShouldBeTrue();
    }

    [Fact]
    public async Task Breadcrumbs_follow_the_deepest_menu_match()
    {
        var contributor = new TestMenuContributor(menu =>
        {
            var payments = new ApplicationMenuItem("payments", "Payments", "/payments");
            payments.AddItem(new ApplicationMenuItem("gateways", "Gateways", "/payments/gateways"));
            menu.AddItem(payments);
        });

        var user = new TestCurrentUser(Guid.NewGuid());
        var manager = CreateMenuManager(contributor, new AlwaysAllowPermissionChecker(), user);
        var breadcrumbs = new DefaultBreadcrumbService(manager, user);

        var trail = await breadcrumbs.GetBreadcrumbsForUrlAsync("https://app.local/payments/gateways");
        trail.Select(item => item.Text).ShouldBe(new[] { "Payments", "Gateways" });
        trail[^1].Url.ShouldBeNull();
    }

    [Fact]
    public async Task Breadcrumb_cache_rebuilds_when_the_current_user_changes()
    {
        var contributor = new TestMenuContributor(menu =>
        {
            menu.AddItem(new ApplicationMenuItem("home", "Home", "/home"));
            menu.AddItem(new ApplicationMenuItem("admin", "Admin", "/admin", requiredPermissionName: "Admin"));
        });

        var user = new TestCurrentUser(Guid.NewGuid());
        var permissions = new MutablePermissionChecker();
        permissions.Grant("Admin");
        var manager = CreateMenuManager(contributor, permissions, user);
        var breadcrumbs = new DefaultBreadcrumbService(manager, user);

        (await breadcrumbs.GetBreadcrumbsForUrlAsync("/admin")).ShouldNotBeEmpty();

        user.Id = Guid.NewGuid();
        permissions.Revoke("Admin");
        (await breadcrumbs.GetBreadcrumbsForUrlAsync("/admin")).ShouldBeEmpty();
    }

    [Fact]
    public void Page_layout_reset_keeps_content_stamped_for_the_open_navigation()
    {
        var layout = new DefaultPageLayout();
        layout.Title = "Old";
        layout.BeginNavigation();
        layout.Title = "New";
        layout.Reset();
        layout.Title.ShouldBe("New");

        layout.Reset();
        layout.Title.ShouldBeNull();
    }

    [Fact]
    public void Theme_selector_requires_a_registered_theme()
    {
        var selector = new DefaultThemeSelector(Options.Create(new ThemingOptions()));
        Should.Throw<InvalidOperationException>(() => selector.GetCurrentThemeInfo());
    }

    [Fact]
    public void AddSufiUIServices_registers_the_host_tenant_default()
    {
        var services = new ServiceCollection();
        services.AddSufiUIServices();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var tenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        tenant.IsAvailable.ShouldBeFalse();
        tenant.Id.ShouldBeNull();
        scope.ServiceProvider.GetRequiredService<IAlertManager>().ShouldBeOfType<DefaultAlertManager>();
    }

    [Fact]
    public async Task Language_provider_marks_persian_as_rtl()
    {
        var options = new AbpLocalizationOptions();
        options.Languages.Add(new LanguageInfo("fa", "fa", "فارسی"));
        options.Languages.Add(new LanguageInfo("en", "en", "English"));
        var provider = new SufiChain.SufiPlatform.UI.Services.Localization.DefaultLanguageProvider(Options.Create(options));

        var languages = await provider.GetLanguagesAsync();
        languages.Single(language => language.CultureName == "fa").IsRtl.ShouldBeTrue();
        languages.Single(language => language.CultureName == "en").IsRtl.ShouldBeFalse();
    }

    [Fact]
    public void Alert_manager_adds_and_clears_alerts()
    {
        var alerts = new DefaultAlertManager();
        var raised = 0;
        alerts.OnAlertsChanged += () => raised++;

        alerts.Success("Saved");
        alerts.Alerts.Count.ShouldBe(1);
        alerts.ClearAlerts();
        alerts.Alerts.ShouldBeEmpty();
        raised.ShouldBe(2);
    }

    private static DefaultMenuManager CreateMenuManager(
        IMenuContributor contributor,
        ISufiPermissionChecker permissionChecker,
        ICurrentUserAccessor currentUser)
    {
        var services = new ServiceCollection().BuildServiceProvider();
        var options = new SufiNavigationOptions();
        options.MenuContributors.Add(contributor);
        return new DefaultMenuManager(services, Options.Create(options), permissionChecker, currentUser);
    }

    private sealed class TestMenuContributor : IMenuContributor
    {
        private readonly Action<ApplicationMenu> _configure;

        public TestMenuContributor(Action<ApplicationMenu> configure)
        {
            _configure = configure;
        }

        public Task ConfigureMenuAsync(MenuConfigurationContext context)
        {
            if (context.Menu.Name == StandardMenus.Main)
            {
                _configure(context.Menu);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class DenyPermissionChecker : ISufiPermissionChecker
    {
        private readonly HashSet<string> _denied;

        public DenyPermissionChecker(params string[] denied)
        {
            _denied = new HashSet<string>(denied, StringComparer.Ordinal);
        }

        public Task<bool> IsGrantedAsync(string permissionName)
        {
            return Task.FromResult(!_denied.Contains(permissionName));
        }

        public Task<Dictionary<string, bool>> IsGrantedAsync(IEnumerable<string> permissionNames)
        {
            return Task.FromResult(permissionNames.Distinct(StringComparer.Ordinal)
                .ToDictionary(name => name, name => !_denied.Contains(name), StringComparer.Ordinal));
        }
    }

    private sealed class MutablePermissionChecker : ISufiPermissionChecker
    {
        private readonly HashSet<string> _granted = new(StringComparer.Ordinal);

        public void Grant(string permissionName) => _granted.Add(permissionName);

        public void Revoke(string permissionName) => _granted.Remove(permissionName);

        public Task<bool> IsGrantedAsync(string permissionName)
        {
            return Task.FromResult(_granted.Contains(permissionName));
        }

        public Task<Dictionary<string, bool>> IsGrantedAsync(IEnumerable<string> permissionNames)
        {
            return Task.FromResult(permissionNames.Distinct(StringComparer.Ordinal)
                .ToDictionary(name => name, name => _granted.Contains(name), StringComparer.Ordinal));
        }
    }

    private sealed class TestCurrentUser : ICurrentUserAccessor
    {
        public TestCurrentUser(Guid? id)
        {
            Id = id;
        }

        public bool IsAuthenticated => Id.HasValue;
        public Guid? Id { get; set; }
        public string? UserName => "tester";
        public string? Name => "Tester";
        public string? SurName => null;
        public string? PhoneNumber => null;
        public bool PhoneNumberVerified => false;
        public string? Email => null;
        public bool EmailVerified => false;
        public Guid? TenantId => null;
        public string[] Roles => [];
        public System.Security.Claims.Claim? FindClaim(string claimType) => null;
        public System.Security.Claims.Claim[] FindClaims(string claimType) => [];
        public System.Security.Claims.Claim[] GetAllClaims() => [];
        public bool IsInRole(string roleName) => false;
    }
}
