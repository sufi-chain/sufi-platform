using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.UI.Authorization;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Services.Navigation;
using SufiChain.SufiPlatform.UI.Users;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

/// <summary>
/// A required feature does not remove the menu item. Permission still does.
/// The open page shows that the feature is off.
/// </summary>
public class DefaultMenuManagerFeatureFilteringTests
{
    private const string KnowledgeBaseFeature = "HelpDesk.KnowledgeBase";
    private const string TicketingFeature = "HelpDesk.Ticketing";

    [Fact]
    public async Task Item_with_a_disabled_feature_stays_visible()
    {
        var manager = Build(menu => menu
            .AddItem(new ApplicationMenuItem("kb", "KnowledgeBase", "/panel/kb")
                .RequireFeatures(KnowledgeBaseFeature))
            .AddItem(new ApplicationMenuItem("tickets", "Ticketing", "/panel/tickets")));

        var result = await manager.GetMainMenuAsync();

        result.Items.ShouldContain(item => item.Name == "kb");
        result.Items.ShouldContain(item => item.Name == "tickets");
        result.Items.Single(item => item.Name == "kb").GetRequiredFeatures().ShouldContain(KnowledgeBaseFeature);
    }

    [Fact]
    public async Task Disabled_features_keep_the_parent_and_its_children()
    {
        var manager = Build(menu =>
        {
            var parent = new ApplicationMenuItem("helpdesk", "HelpDesk");
            parent.AddItem(new ApplicationMenuItem("kb", "KnowledgeBase", "/panel/kb")
                .RequireFeatures(KnowledgeBaseFeature));
            parent.AddItem(new ApplicationMenuItem("tickets", "Ticketing", "/panel/tickets")
                .RequireFeatures(TicketingFeature));
            menu.AddItem(parent);
            menu.AddItem(new ApplicationMenuItem("dashboard", "Dashboard", "/panel"));
        });

        var result = await manager.GetMainMenuAsync();

        var helpDesk = result.Items.Single(item => item.Name == "helpdesk");
        helpDesk.Items.ShouldContain(item => item.Name == "kb");
        helpDesk.Items.ShouldContain(item => item.Name == "tickets");
        result.Items.ShouldContain(item => item.Name == "dashboard");
    }

    [Fact]
    public async Task Icon_rail_zone_hides_when_the_user_has_no_visible_items()
    {
        var manager = BuildGranted(
            granted: ["SufiAI.WorkspaceChat"],
            menu =>
            {
                var zone = new ApplicationMenuItem("SufiAI", "Hooshvares", icon: "sparkles");
                zone.AddItem(new ApplicationMenuItem("SufiAI.WorkspaceChat", "Chat", "/panel/admin/ai/chat")
                    .RequirePermissions("SufiAI.WorkspaceChat"));
                zone.AddItem(new ApplicationMenuItem("SufiAI.UsageAnalytics", "Usage", "/panel/admin/ai/usage-analytics")
                    .RequirePermissions("SufiAI.AI"));
                zone.AddItem(new ApplicationMenuItem("SufiAI.Hooshvare", "Hooshvares", "/panel/admin/ai/hooshvare")
                    .RequirePermissions("SufiAI.Hooshvare"));
                menu.AddItem(zone);
            });

        var plain = await manager.GetMainMenuAsync();
        var zone = plain.Items.ShouldHaveSingleItem();
        zone.Items.ShouldContain(item => item.Url == "/panel/admin/ai/chat");
        zone.Items.ShouldNotContain(item => item.Url == "/panel/admin/ai/usage-analytics");
        zone.Items.ShouldNotContain(item => item.Url == "/panel/admin/ai/hooshvare");

        var noGrants = BuildGranted([], menu =>
        {
            var zone = new ApplicationMenuItem("SufiAI", "Hooshvares");
            zone.AddItem(new ApplicationMenuItem("SufiAI.UsageAnalytics", "Usage", "/panel/admin/ai/usage-analytics")
                .RequirePermissions("SufiAI.AI"));
            menu.AddItem(zone);
        });
        (await noGrants.GetMainMenuAsync()).Items.ShouldNotContain(item => item.Name == "SufiAI");

        var admin = BuildGranted(["SufiAI.AI"], menu =>
        {
            var zone = new ApplicationMenuItem("SufiAI", "Hooshvares");
            zone.AddItem(new ApplicationMenuItem("SufiAI.UsageAnalytics", "Usage", "/panel/admin/ai/usage-analytics")
                .RequirePermissions("SufiAI.AI"));
            menu.AddItem(zone);
        });
        (await admin.GetMainMenuAsync()).Items.ShouldContain(item =>
            item.Items.Any(child => child.Url == "/panel/admin/ai/usage-analytics"));
    }

    [Fact]
    public async Task A_gated_leaf_stays_beside_its_siblings()
    {
        var manager = Build(menu =>
        {
            var parent = new ApplicationMenuItem("helpdesk", "HelpDesk");
            parent.AddItem(new ApplicationMenuItem("kb", "KnowledgeBase", "/panel/kb")
                .RequireFeatures(KnowledgeBaseFeature));
            parent.AddItem(new ApplicationMenuItem("tickets", "Ticketing", "/panel/tickets"));
            menu.AddItem(parent);
        });

        var result = await manager.GetMainMenuAsync();

        var helpDesk = result.Items.Single(item => item.Name == "helpdesk");
        helpDesk.Items.ShouldContain(item => item.Name == "kb");
        helpDesk.Items.ShouldContain(item => item.Name == "tickets");
    }

    public static DefaultMenuManager BuildGranted(string[] granted, Action<ApplicationMenu> configure)
    {
        var options = new SufiNavigationOptions();
        options.MenuContributors.Add(new TestMenuContributor(configure));
        var permissionChecker = Substitute.For<ISufiPermissionChecker>();
        permissionChecker.IsGrantedAsync(Arg.Any<string>())
            .Returns(call => Task.FromResult(granted.Contains(call.Arg<string>())));
        permissionChecker.IsGrantedAsync(Arg.Any<IEnumerable<string>>())
            .Returns(callInfo =>
            {
                var names = callInfo.Arg<IEnumerable<string>>();
                return Task.FromResult(names.Distinct().ToDictionary(name => name, name => granted.Contains(name)));
            });
        var currentUser = Substitute.For<ICurrentUserAccessor>();
        currentUser.IsAuthenticated.Returns(true);
        return new DefaultMenuManager(
            new ServiceCollection().BuildServiceProvider(),
            Options.Create(options),
            permissionChecker,
            currentUser);
    }

    private static DefaultMenuManager Build(Action<ApplicationMenu> configure)
    {
        var options = new SufiNavigationOptions();
        options.MenuContributors.Add(new TestMenuContributor(configure));

        var permissionChecker = Substitute.For<ISufiPermissionChecker>();
        permissionChecker.IsGrantedAsync(Arg.Any<string>())
            .Returns(Task.FromResult(true));
        permissionChecker.IsGrantedAsync(Arg.Any<IEnumerable<string>>())
            .Returns(callInfo =>
            {
                var names = callInfo.Arg<IEnumerable<string>>();
                return Task.FromResult(names.Distinct().ToDictionary(name => name, _ => true));
            });

        var currentUser = Substitute.For<ICurrentUserAccessor>();
        currentUser.IsAuthenticated.Returns(true);

        return new DefaultMenuManager(
            new ServiceCollection().BuildServiceProvider(),
            Options.Create(options),
            permissionChecker,
            currentUser);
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
            _configure(context.Menu);
            return Task.CompletedTask;
        }
    }
}
