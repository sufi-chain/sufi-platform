using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

public class TokenlessVisitorInboxTests
{
    [Fact]
    public async Task ResolveInboxAsync_Tokenless_UsesPickedInbox()
    {
        var fixture = new Fixture(liveChat: true, widget: true);
        var resolved = await fixture.Service.ResolveInboxAsync("");
        resolved.InboxId.ShouldBe(fixture.InboxId);
        resolved.InboxId.ShouldNotBe(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    }

    [Fact]
    public async Task Empty_token_resolves_the_default_inbox_and_starts_with_its_embed_token()
    {
        var fixture = new Fixture(liveChat: true, widget: true);
        var resolved = await fixture.Service.ResolveInboxAsync("");
        resolved.InboxId.ShouldBe(fixture.InboxId);
        resolved.AllowAnonymous.ShouldBeTrue();

        var started = await fixture.Service.StartSessionAsync(new StartVisitorSessionInput
        {
            EmbedToken = "",
            AnonymousVisitorId = "visitor-1"
        });

        started.ChatSessionId.ShouldBe(fixture.Profile.ChatSessionId);
        fixture.StartedEmbedToken.ShouldBe("stored-embed-token");
    }

    [Fact]
    public async Task Empty_token_is_not_found_when_live_chat_is_off()
    {
        var fixture = new Fixture(liveChat: false, widget: true);
        var error = await Should.ThrowAsync<BusinessException>(() => fixture.Service.ResolveInboxAsync(""));
        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
    }

    [Fact]
    public async Task Empty_token_is_not_found_when_the_default_inbox_id_is_stale()
    {
        var fixture = new Fixture(liveChat: true, widget: true, staleDefaultInbox: true);
        var error = await Should.ThrowAsync<BusinessException>(() => fixture.Service.ResolveInboxAsync(""));
        error.Code.ShouldBe(LiveChatErrorCodes.InboxNotFound);
    }

    [Fact]
    public async Task Starter_text_is_returned_as_the_visitor_welcome()
    {
        var fixture = new Fixture(liveChat: true, widget: true, starterText: "  QA-WELCOME-1123  ");
        var resolved = await fixture.Service.ResolveInboxAsync("presented-token");
        resolved.WelcomeMessage.ShouldBe("QA-WELCOME-1123");
    }

    [Fact]
    public async Task Empty_starter_text_leaves_the_welcome_empty()
    {
        var fixture = new Fixture(liveChat: true, widget: true, starterText: "   ");
        var resolved = await fixture.Service.ResolveInboxAsync("presented-token");
        resolved.WelcomeMessage.ShouldBeNull();
    }

    [Fact]
    public async Task Starter_text_is_capped_at_the_widget_limit()
    {
        var fixture = new Fixture(liveChat: true, widget: true, starterText: new string('a', 300));
        var resolved = await fixture.Service.ResolveInboxAsync("presented-token");
        resolved.WelcomeMessage!.Length.ShouldBe(LiveChatConsts.MaxWidgetStarterTextLength);
        resolved.WelcomeMessage.ShouldBe(new string('a', LiveChatConsts.MaxWidgetStarterTextLength));
    }

    [Fact]
    public async Task ResolveInbox_LanguageStepOn_FeatureOff_NoStep()
    {
        var fixture = new Fixture(liveChat: true, widget: true, interactiveIntake: false, languageStep: true, languages: ["fa", "en"]);
        var resolved = await fixture.Service.ResolveInboxAsync("presented-token");
        resolved.LanguageStepEnabled.ShouldBeFalse();
        resolved.OfferedLanguages.ShouldBeEmpty();
    }

    [Fact]
    public async Task ResolveInbox_LanguageStepOn_FeatureOn_WithLanguages_ShowsStep()
    {
        var fixture = new Fixture(liveChat: true, widget: true, interactiveIntake: true, languageStep: true, languages: ["en", "fa"]);
        var resolved = await fixture.Service.ResolveInboxAsync("presented-token");
        resolved.LanguageStepEnabled.ShouldBeTrue();
        resolved.OfferedLanguages.ShouldBe(["fa", "en"]);
    }

    [Fact]
    public void InboxEditor_FeatureOff_DisablesIntake_And_FeatureOnWithoutLanguages_BlocksSave()
    {
        LiveChatInboxEditorIntake.ControlsEnabled(false).ShouldBeFalse();
        LiveChatInboxEditorIntake.ControlsEnabled(true).ShouldBeTrue();
        LiveChatInboxEditorIntake.BlockSaveForMissingLanguages(true, true, 0).ShouldBeTrue();
        LiveChatInboxEditorIntake.BlockSaveForMissingLanguages(true, true, 1).ShouldBeFalse();
        LiveChatInboxEditorIntake.BlockSaveForMissingLanguages(false, true, 0).ShouldBeFalse();
    }

    [Fact]
    public async Task Presented_token_still_resolves_that_inbox()
    {
        var fixture = new Fixture(liveChat: true, widget: true);
        var resolved = await fixture.Service.ResolveInboxAsync("presented-token");
        resolved.InboxId.ShouldBe(fixture.InboxId);
        fixture.StartedEmbedToken.ShouldBeNull();
    }

    [Fact]
    public async Task Launcher_is_present_only_when_the_widget_feature_and_default_inbox_are_on()
    {
        var enabled = new Fixture(liveChat: true, widget: true);
        (await enabled.Launcher.IsEnabledAsync()).ShouldBeTrue();

        var widgetOff = new Fixture(liveChat: true, widget: false);
        (await widgetOff.Launcher.IsEnabledAsync()).ShouldBeFalse();

        var chatOff = new Fixture(liveChat: false, widget: true);
        (await chatOff.Launcher.IsEnabledAsync()).ShouldBeFalse();
    }

    private sealed class Fixture
    {
        public Fixture(
            bool liveChat,
            bool widget,
            bool staleDefaultInbox = false,
            string? starterText = null,
            bool interactiveIntake = false,
            bool languageStep = false,
            IReadOnlyList<string>? languages = null)
        {
            InboxId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
            var projectId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
            var tenantId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
            var defaultInboxId = staleDefaultInbox
                ? Guid.Parse("99999999-9999-9999-9999-999999999999")
                : InboxId;
            Profile = new LiveChatSessionProfile(
                Guid.NewGuid(),
                Guid.NewGuid(),
                InboxId,
                projectId,
                isAnonymous: true,
                visitorDisplayName: "Visitor",
                tenantId,
                HandoffMode.Waiting);

            var policy = new LiveChatInboxPolicy
            {
                InboxId = InboxId,
                ProjectId = projectId,
                TenantId = tenantId,
                AllowAnonymous = true,
                RequireContactBeforeChat = false,
                AiEnabled = false,
                InitialHandoffMode = LiveChatInitialHandoffMode.StartWithQueue,
                AllowOperatorToAiHandoff = false,
                AllowAiToOperatorHandoff = true,
                AllowCreateTicket = true,
                AutoCreateTicketOnClose = false,
                StarterText = starterText,
                LanguageStepEnabled = languageStep,
                OfferedLanguages = languages ?? Array.Empty<string>()
            };
            var stored = new LiveChatInboxConfig(
                InboxId,
                projectId,
                HelpDeskVisitorSupport.InboxName,
                HelpDeskVisitorSupport.InboxSlug,
                allowAnonymous: true,
                aiEnabled: false,
                tenantId,
                embedToken: "stored-embed-token");

            var resolver = Substitute.For<ILiveChatInboxResolver>();
            resolver.FindByEmbedTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(policy);
            resolver.FindByIdAsync(InboxId, Arg.Any<CancellationToken>()).Returns(policy);
            if (staleDefaultInbox)
            {
                resolver.FindByIdAsync(defaultInboxId, Arg.Any<CancellationToken>())
                    .Returns((LiveChatInboxPolicy?)null);
            }

            var inboxRepository = Substitute.For<ILiveChatInboxConfigRepository>();
            inboxRepository.GetAsync(InboxId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(stored);
            var decoy = new LiveChatInboxConfig(
                Guid.Parse("11111111-1111-1111-1111-111111111111"),
                projectId,
                "Other anonymous",
                "other-anonymous",
                allowAnonymous: true,
                aiEnabled: false,
                tenantId);
            decoy.SetRequireContactBeforeChat(false);
            inboxRepository.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(new List<LiveChatInboxConfig> { decoy, stored });

            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChat).Returns(liveChat);
            features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatWidget).Returns(widget);
            features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatInteractiveIntake).Returns(interactiveIntake);
            var settingProvider = Substitute.For<ISettingProvider>();
            settingProvider.GetOrNullAsync(HelpDeskSettings.LiveChatDefaultInboxId)
                .Returns(defaultInboxId.ToString("D"));

            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns((Guid?)null);
            user.IsAuthenticated.Returns(false);
            var tenant = Substitute.For<ICurrentTenant>();
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);
            var guid = Substitute.For<IGuidGenerator>();
            guid.Create().Returns(_ => Guid.NewGuid());
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guid);
            lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
            lazy.LazyGetRequiredService<ISettingProvider>().Returns(settingProvider);
            lazy.LazyGetRequiredService<ILiveChatInboxConfigRepository>().Returns(inboxRepository);

            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
            var presence = Substitute.For<IOperatorPresenceRepository>();
            presence.GetPotentiallyOnlineAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns(new List<OperatorPresence>());

            Service = new LiveChatVisitorAppService(
                resolver,
                new RecordingStarter(this),
                Substitute.For<ILiveChatSessionProfileRepository>(),
                Substitute.For<ILiveChatChatIntegration>(),
                Substitute.For<LiveChatPresenceService>(Substitute.For<IOperatorPresenceRepository>()),
                presence,
                Substitute.For<IIdentityUserIntegrationService>(),
                localizer,
                Substitute.For<ILogger<LiveChatVisitorAppService>>(),
                new LiveChatVisitorAccessChecker(
                    Substitute.For<IChatParticipantRepository>(),
                    user,
                    tenant,
                    Substitute.For<Volo.Abp.Authorization.Permissions.IPermissionChecker>()),
                Substitute.For<IChatParticipantRepository>())
            {
                LazyServiceProvider = lazy
            };
            Launcher = new VisitorChatLauncherSource(features, settingProvider);
        }

        public Guid InboxId { get; }

        public LiveChatVisitorAppService Service { get; }

        public VisitorChatLauncherSource Launcher { get; }

        public LiveChatSessionProfile Profile { get; }

        public string? StartedEmbedToken { get; private set; }

        private sealed class RecordingStarter : ILiveChatSessionStarter
        {
            private readonly Fixture _fixture;

            public RecordingStarter(Fixture fixture) => _fixture = fixture;

            public Task<LiveChatSessionProfile> StartForVisitorAsync(
                string inboxEmbedToken,
                string? visitorDisplayName,
                bool isAnonymous,
                string? anonymousVisitorId = null,
                string? invitationToken = null,
                LiveChatCrmInvitationContextDto? visitorContactContext = null,
                string? visitorCulture = null,
                bool forceWaitingHandoff = false,
                LiveChatSessionIntakeLink? intake = null,
                CancellationToken cancellationToken = default)
            {
                _fixture.StartedEmbedToken = inboxEmbedToken;
                return Task.FromResult(_fixture.Profile);
            }
        }
    }
}
