using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Data;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Data;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Data;

public class DefaultVisitorLiveChatInboxDataSeedContributorTests
{
    [Fact]
    public async Task Seed_resolves_a_default_inbox_on_the_host_database_and_a_separate_tenant_database()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        await fixture.Seed.SeedAsync(new DataSeedContext(null));
        await fixture.Seed.SeedAsync(new DataSeedContext(tenantId));
        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.InboxesIn("HostDb").Count.ShouldBe(1);
        fixture.InboxesIn("TenantDb:" + tenantId.ToString("N")).Count.ShouldBe(1);
        fixture.InboxesIn("HostDb")[0].Id.ShouldNotBe(fixture.InboxesIn("TenantDb:" + tenantId.ToString("N"))[0].Id);

        var hostInbox = fixture.InboxesIn("HostDb")[0];
        var tenantInbox = fixture.InboxesIn("TenantDb:" + tenantId.ToString("N"))[0];
        hostInbox.TenantId.ShouldBeNull();
        tenantInbox.TenantId.ShouldBe(tenantId);
        hostInbox.AllowAnonymous.ShouldBeTrue();
        tenantInbox.AllowAnonymous.ShouldBeTrue();
        hostInbox.RequireContactBeforeChat.ShouldBeFalse();
        hostInbox.Slug.ShouldBe(HelpDeskVisitorSupport.InboxSlug);
        hostInbox.IsActive.ShouldBeTrue();
        hostInbox.AiEnabled.ShouldBeTrue();
        hostInbox.InitialHandoffMode.ShouldBe(LiveChatInitialHandoffMode.StartWithAi);
        tenantInbox.AiEnabled.ShouldBeTrue();
        tenantInbox.InitialHandoffMode.ShouldBe(LiveChatInitialHandoffMode.StartWithAi);

        fixture.Setting(null).ShouldBe(hostInbox.Id.ToString("D"));
        fixture.Setting(tenantId).ShouldBe(tenantInbox.Id.ToString("D"));

        fixture.FindInbox(null, hostInbox.Id).ShouldBe(hostInbox);
        fixture.FindInbox(null, tenantInbox.Id).ShouldBeNull();
        fixture.FindInbox(tenantId, tenantInbox.Id).ShouldBe(tenantInbox);
        fixture.FindInbox(tenantId, hostInbox.Id).ShouldBeNull();
    }

    [Fact]
    public async Task Seed_does_nothing_when_live_chat_is_off()
    {
        var fixture = new Fixture(liveChatEnabled: false);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.InboxesIn("HostDb").ShouldBeEmpty();
        fixture.Setting(null).ShouldBeNull();
    }

    [Fact]
    public async Task Seed_keeps_an_inbox_the_tenant_already_chose()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var chosen = new LiveChatInboxConfig(
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            "Existing",
            "existing",
            allowAnonymous: true,
            aiEnabled: false);
        fixture.Place(null, chosen);
        fixture.Remember(null, chosen.Id);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.InboxesIn("HostDb").Count.ShouldBe(1);
        fixture.InboxesIn("HostDb")[0].Id.ShouldBe(chosen.Id);
        fixture.Setting(null).ShouldBe(chosen.Id.ToString("D"));
    }

    [Fact]
    public async Task Seed_writes_the_visitor_fixture_when_no_default_inbox_is_configured()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var qa = new LiveChatInboxConfig(
            Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            "QA LiveChat",
            "qa-livechat",
            allowAnonymous: true,
            aiEnabled: false);
        qa.SetRequireContactBeforeChat(false);
        fixture.Place(null, qa);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        var created = fixture.InboxesIn("HostDb").Single(inbox => inbox.Slug == HelpDeskVisitorSupport.InboxSlug);
        fixture.Setting(null).ShouldBe(created.Id.ToString("D"));
        fixture.Setting(null).ShouldNotBe(qa.Id.ToString("D"));
    }

    [Fact]
    public async Task Seed_does_not_replace_a_configured_default_inbox()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var visitor = new LiveChatInboxConfig(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            HelpDeskVisitorSupport.InboxName,
            HelpDeskVisitorSupport.InboxSlug,
            allowAnonymous: true,
            aiEnabled: false);
        visitor.SetRequireContactBeforeChat(false);
        var qa = new LiveChatInboxConfig(
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            "QA LiveChat",
            "qa-livechat",
            allowAnonymous: true,
            aiEnabled: false);
        qa.SetRequireContactBeforeChat(false);
        fixture.Place(null, visitor);
        fixture.Place(null, qa);
        fixture.Remember(null, qa.Id);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.InboxesIn("HostDb").Count.ShouldBe(2);
        fixture.Setting(null).ShouldBe(qa.Id.ToString("D"));
    }

    [Fact]
    public async Task Seed_reseeds_when_the_default_inbox_id_is_stale()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var staleId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        fixture.Remember(null, staleId);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        var created = fixture.InboxesIn("HostDb").Single(inbox => inbox.Slug == HelpDeskVisitorSupport.InboxSlug);
        fixture.Setting(null).ShouldBe(created.Id.ToString("D"));
        fixture.Setting(null).ShouldNotBe(staleId.ToString("D"));
    }

    [Fact]
    public async Task Seed_reseeds_when_the_default_inbox_is_inactive()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var inactive = new LiveChatInboxConfig(
            Guid.Parse("55555555-5555-5555-5555-555555555555"),
            Guid.Parse("66666666-6666-6666-6666-666666666666"),
            "Inactive",
            "inactive-inbox",
            allowAnonymous: true,
            aiEnabled: false);
        inactive.SetRequireContactBeforeChat(false);
        inactive.Deactivate();
        fixture.Place(null, inactive);
        fixture.Remember(null, inactive.Id);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        var created = fixture.InboxesIn("HostDb").Single(inbox => inbox.Slug == HelpDeskVisitorSupport.InboxSlug);
        fixture.Setting(null).ShouldBe(created.Id.ToString("D"));
        fixture.Setting(null).ShouldNotBe(inactive.Id.ToString("D"));
    }

    [Fact]
    public async Task Seed_starts_the_existing_visitor_inbox_with_customer_support_ai()
    {
        var fixture = new Fixture(liveChatEnabled: true);
        var visitor = new LiveChatInboxConfig(
            Guid.Parse("77777777-7777-7777-7777-777777777777"),
            Guid.Parse("88888888-8888-8888-8888-888888888888"),
            HelpDeskVisitorSupport.InboxName,
            HelpDeskVisitorSupport.InboxSlug,
            allowAnonymous: true,
            aiEnabled: false);
        visitor.SetRequireContactBeforeChat(false);
        fixture.Place(null, visitor);
        fixture.Remember(null, visitor.Id);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        visitor.AiEnabled.ShouldBeTrue();
        visitor.InitialHandoffMode.ShouldBe(LiveChatInitialHandoffMode.StartWithAi);
        fixture.Setting(null).ShouldBe(visitor.Id.ToString("D"));
        fixture.InboxesIn("HostDb").Count.ShouldBe(1);
    }

    private sealed class Fixture
    {
        private readonly Dictionary<string, List<LiveChatInboxConfig>> _inboxes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<HelpDeskProject>> _projects = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _settings = new(StringComparer.Ordinal);
        private readonly ICurrentTenant _current;

        public Fixture(bool liveChatEnabled)
        {
            _current = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);
            var projects = Substitute.For<IHelpDeskProjectRepository>();
            var inboxes = Substitute.For<ILiveChatInboxConfigRepository>();
            var settings = Substitute.For<ISettingManager>();
            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChat).Returns(liveChatEnabled);
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());

            projects.FindBySlugAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var slug = call.Arg<string>();
                    return Projects().FirstOrDefault(project => project.Slug == slug);
                });
            projects.InsertAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var project = call.Arg<HelpDeskProject>();
                    Projects().Add(project);
                    return project;
                });

            inboxes.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => FindInbox(_current.Id, call.Arg<Guid>()));
            inboxes.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => Inboxes().ToList());
            inboxes.FindBySlugAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var projectId = call.Arg<Guid>();
                    var slug = call.Arg<string>();
                    return Inboxes().FirstOrDefault(inbox => inbox.ProjectId == projectId && inbox.Slug == slug);
                });
            inboxes.InsertAsync(Arg.Any<LiveChatInboxConfig>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var inbox = call.Arg<LiveChatInboxConfig>();
                    Inboxes().Add(inbox);
                    return inbox;
                });
            inboxes.UpdateAsync(Arg.Any<LiveChatInboxConfig>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<LiveChatInboxConfig>());

            settings.GetOrNullAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<bool>())
                .Returns(call => Setting(call.Arg<Guid?>()));
            settings.SetGlobalAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(call =>
                {
                    Remember(null, Guid.Parse(call.ArgAt<string>(1)));
                    return Task.CompletedTask;
                });
            settings.SetForTenantAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>())
                .Returns(call =>
                {
                    Remember(call.ArgAt<Guid>(0), Guid.Parse(call.ArgAt<string>(2)));
                    return Task.CompletedTask;
                });

            Seed = new DefaultVisitorLiveChatInboxDataSeedContributor(
                projects,
                inboxes,
                settings,
                features,
                _current,
                guids);
        }

        public DefaultVisitorLiveChatInboxDataSeedContributor Seed { get; }

        public List<LiveChatInboxConfig> InboxesIn(string connection) =>
            _inboxes.TryGetValue(connection, out var found) ? found : [];

        public string? Setting(Guid? tenantId) =>
            _settings.TryGetValue(Key(tenantId), out var value) ? value : null;

        public LiveChatInboxConfig? FindInbox(Guid? tenantId, Guid inboxId) =>
            InboxesFor(tenantId).FirstOrDefault(inbox => inbox.Id == inboxId);

        public void Place(Guid? tenantId, LiveChatInboxConfig inbox)
        {
            var previous = _current.Id;
            using (_current.Change(tenantId))
            {
                Inboxes().Add(inbox);
            }

            if (previous != _current.Id)
            {
                throw new InvalidOperationException("Tenant scope leaked.");
            }
        }

        public void Remember(Guid? tenantId, Guid inboxId) =>
            _settings[Key(tenantId)] = inboxId.ToString("D");

        private List<LiveChatInboxConfig> Inboxes() => Bucket(_inboxes);

        private List<HelpDeskProject> Projects() => Bucket(_projects);

        private List<LiveChatInboxConfig> InboxesFor(Guid? tenantId)
        {
            var connection = tenantId == null ? "HostDb" : "TenantDb:" + tenantId.Value.ToString("N");
            return InboxesIn(connection);
        }

        private List<T> Bucket<T>(Dictionary<string, List<T>> store)
        {
            var connection = _current.Id == null ? "HostDb" : "TenantDb:" + _current.Id.Value.ToString("N");
            if (!store.TryGetValue(connection, out var bucket))
            {
                bucket = [];
                store[connection] = bucket;
            }

            return bucket;
        }

        private static string Key(Guid? tenantId) =>
            HelpDeskSettings.LiveChatDefaultInboxId + "|" + (tenantId?.ToString("D") ?? "host");
    }
}
