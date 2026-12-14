using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using Shouldly;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

public class SettingsGroupCatalogTests
{
    [Fact]
    public async Task A_denied_contributor_adds_no_section()
    {
        var groups = await SettingsGroupCatalog.LoadAsync(
            [new FakeContributor(allow: false, throwOnCheck: false, throwAfterAdd: false)],
            new ServiceCollection().BuildServiceProvider());

        groups.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_throwing_permission_check_stays_visible_as_unavailable()
    {
        var groups = await SettingsGroupCatalog.LoadAsync(
            [new FakeContributor(allow: true, throwOnCheck: true, throwAfterAdd: false)],
            new ServiceCollection().BuildServiceProvider());

        groups.Count.ShouldBe(1);
        groups[0].Unavailable.ShouldBeTrue();
        groups[0].Id.ShouldStartWith("unavailable-");
    }

    [Fact]
    public async Task A_contributor_that_throws_after_adding_a_group_stays_visible_and_the_others_remain()
    {
        var groups = await SettingsGroupCatalog.LoadAsync(
            [
                new FakeContributor(allow: true, throwOnCheck: false, throwAfterAdd: true, id: "email", order: 100),
                new FakeContributor(allow: true, throwOnCheck: false, throwAfterAdd: false, id: "identity", order: 200)
            ],
            new ServiceCollection().BuildServiceProvider());

        groups.Select(group => group.Id).ShouldBe(["identity", "unavailable-0-FakeContributor"]);
        groups.Single(group => group.Id == "identity").Unavailable.ShouldBeFalse();
        groups.Single(group => group.Unavailable).ReadOnly.ShouldBeTrue();
    }

    [Fact]
    public async Task A_slow_contributor_does_not_drop_a_fast_one()
    {
        var groups = await SettingsGroupCatalog.LoadAsync(
            [
                new SlowContributor(),
                new FakeContributor(allow: true, throwOnCheck: false, throwAfterAdd: false, id: "identity", order: 200)
            ],
            new ServiceCollection().BuildServiceProvider(),
            contributorTimeout: TimeSpan.FromMilliseconds(40));

        groups.Select(group => group.Id).ShouldBe(["identity", "unavailable-0-SlowContributor"]);
    }

    [Fact]
    public async Task Authorization_scope_stops_waiting_when_authentication_state_never_arrives()
    {
        var started = Stopwatch.GetTimestamp();

        await Should.ThrowAsync<TimeoutException>(() =>
            SettingComponentAuthorizationScope.EnterAsync(
                new HangingAuthenticationStateProvider(),
                new UnusedPrincipal(),
                TimeSpan.FromMilliseconds(40)));

        Stopwatch.GetElapsedTime(started).ShouldBeLessThan(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Granted_groups_keep_their_icons_and_sort_by_order()
    {
        var groups = await SettingsGroupCatalog.LoadAsync(
            [
                new FakeContributor(allow: true, throwOnCheck: false, throwAfterAdd: false, id: "identity", order: 200, icon: "user-cog"),
                new FakeContributor(allow: true, throwOnCheck: false, throwAfterAdd: false, id: "email", order: 100, icon: "mail")
            ],
            new ServiceCollection().BuildServiceProvider());

        groups.Select(group => group.Id).ShouldBe(["email", "identity"]);
        groups.Select(group => group.Icon).ShouldBe(["mail", "user-cog"]);
    }

    private sealed class FakeContributor : ISettingComponentContributor
    {
        private readonly bool _allow;
        private readonly bool _throwOnCheck;
        private readonly bool _throwAfterAdd;
        private readonly string _id;
        private readonly int _order;
        private readonly string _icon;

        public FakeContributor(bool allow, bool throwOnCheck, bool throwAfterAdd, string id = "email", int order = 100, string icon = "mail")
        {
            _allow = allow;
            _throwOnCheck = throwOnCheck;
            _throwAfterAdd = throwAfterAdd;
            _id = id;
            _order = order;
            _icon = icon;
        }

        public Task ConfigureAsync(SettingComponentCreationContext context)
        {
            context.Groups.Add(new SettingComponentGroup
            {
                Id = _id,
                DisplayName = _id,
                Icon = _icon,
                Order = _order,
                ComponentType = typeof(FakeContributor)
            });

            if (_throwAfterAdd)
            {
                throw new InvalidOperationException("configure failed");
            }

            return Task.CompletedTask;
        }

        public Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
        {
            if (_throwOnCheck)
            {
                throw new InvalidOperationException("permission check failed");
            }

            return Task.FromResult(_allow);
        }
    }

    private sealed class SlowContributor : ISettingComponentContributor
    {
        public async Task<bool> CheckPermissionsAsync(SettingComponentCreationContext context)
        {
            await Task.Delay(TimeSpan.FromSeconds(2));
            return true;
        }

        public Task ConfigureAsync(SettingComponentCreationContext context) => Task.CompletedTask;
    }

    private sealed class HangingAuthenticationStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            new TaskCompletionSource<AuthenticationState>().Task;
    }

    private sealed class UnusedPrincipal : ICurrentPrincipalAccessor
    {
        public ClaimsPrincipal Principal => new(new ClaimsIdentity());

        public IDisposable Change(ClaimsPrincipal principal) => throw new InvalidOperationException("auth did not time out");
    }
}

public class SettingGroupEditorTests
{
    [Fact]
    public void Changing_a_value_is_dirty_until_discard_restores_it()
    {
        var model = new SampleSettings { Name = "saved" };
        var editor = new SettingGroupEditor<SampleSettings>(() => model, value => model = value ?? new SampleSettings());
        var changes = 0;
        editor.Changed += () => changes++;

        editor.Capture();
        editor.HasUnsavedChanges.ShouldBeFalse();

        model.Name = "edited";
        editor.Observe();

        editor.HasUnsavedChanges.ShouldBeTrue();
        changes.ShouldBe(1);

        editor.Restore();

        model.Name.ShouldBe("saved");
        editor.HasUnsavedChanges.ShouldBeFalse();
        changes.ShouldBe(2);
    }

    private sealed class SampleSettings
    {
        public string? Name { get; set; }
    }
}
