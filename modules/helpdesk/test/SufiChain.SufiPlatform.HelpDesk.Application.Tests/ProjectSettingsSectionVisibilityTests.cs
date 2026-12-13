using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class ProjectSettingsSectionVisibilityTests
{
    [Fact]
    public async Task A_blank_permission_is_denied()
    {
        var called = false;

        var allowed = await ProjectSettingsSectionVisibility.AllowAsync("  ", _ =>
        {
            called = true;
            return Task.FromResult(true);
        });

        allowed.ShouldBeFalse();
        called.ShouldBeFalse();
    }

    [Fact]
    public async Task A_permission_check_that_throws_is_denied()
    {
        var allowed = await ProjectSettingsSectionVisibility.AllowAsync(
            "HelpDesk.Projects.Edit",
            _ => throw new InvalidOperationException("permission service down"));

        allowed.ShouldBeFalse();
    }

    [Fact]
    public async Task A_granted_permission_is_allowed()
    {
        var allowed = await ProjectSettingsSectionVisibility.AllowAsync(
            "HelpDesk.Projects.Edit",
            permission => Task.FromResult(permission == "HelpDesk.Projects.Edit"));

        allowed.ShouldBeTrue();
    }

    [Fact]
    public async Task A_contributor_without_an_icon_or_component_is_hidden()
    {
        var definition = new ProjectSettingsTabDefinition
        {
            Id = "menu",
            Permission = "HelpDesk.Projects"
        };

        var visible = await ProjectSettingsSectionVisibility.IsContributorVisibleAsync(
            definition,
            _ => Task.FromResult(true),
            _ => Task.FromResult(true));

        visible.ShouldBeFalse();
    }

    [Fact]
    public async Task A_feature_check_that_throws_hides_the_contributor()
    {
        var definition = Contributor("HelpDesk.Ticketing", permission: "HelpDesk.Ticketing.ManageRouting");

        var visible = await ProjectSettingsSectionVisibility.IsContributorVisibleAsync(
            definition,
            _ => Task.FromResult(true),
            _ => throw new InvalidOperationException("feature service down"));

        visible.ShouldBeFalse();
    }

    [Fact]
    public async Task Any_granted_permission_shows_the_contributor_when_no_single_permission_is_set()
    {
        var definition = Contributor(feature: null, permission: null);
        definition.AnyPermissions = ["HelpDesk.Ticketing.ManageSla", "HelpDesk.Ticketing.ManageRouting"];

        var visible = await ProjectSettingsSectionVisibility.IsContributorVisibleAsync(
            definition,
            permission => Task.FromResult(permission == "HelpDesk.Ticketing.ManageRouting"),
            _ => Task.FromResult(true));

        visible.ShouldBeTrue();
    }

    [Fact]
    public async Task A_contributor_with_no_permission_is_hidden()
    {
        var definition = Contributor(feature: null, permission: null);

        var visible = await ProjectSettingsSectionVisibility.IsContributorVisibleAsync(
            definition,
            _ => Task.FromResult(true),
            _ => Task.FromResult(true));

        visible.ShouldBeFalse();
    }

    [Fact]
    public async Task A_disabled_feature_keeps_the_section_disabled_when_the_permission_is_granted()
    {
        var definition = Contributor("HelpDesk.LiveChat", "HelpDesk.LiveChat.ManageInboxes");

        var availability = await ProjectSettingsSectionVisibility.ResolveContributorAsync(
            definition,
            _ => Task.FromResult(true),
            _ => Task.FromResult(false));

        availability.ShouldBe(ProjectSettingsContributorAvailability.Disabled);
    }

    [Fact]
    public async Task A_disabled_feature_stays_hidden_when_the_permission_is_denied()
    {
        var featureChecked = false;
        var definition = Contributor("HelpDesk.LiveChat", "HelpDesk.LiveChat.ManageInboxes");

        var availability = await ProjectSettingsSectionVisibility.ResolveContributorAsync(
            definition,
            _ => Task.FromResult(false),
            _ =>
            {
                featureChecked = true;
                return Task.FromResult(false);
            });

        availability.ShouldBe(ProjectSettingsContributorAvailability.Hidden);
        featureChecked.ShouldBeFalse();
    }

    private static ProjectSettingsTabDefinition Contributor(string? feature, string? permission) => new()
    {
        Id = "ticketing",
        Icon = "life-buoy",
        Feature = feature,
        Permission = permission,
        ComponentType = typeof(ProjectSettingsSectionVisibilityTests)
    };
}
