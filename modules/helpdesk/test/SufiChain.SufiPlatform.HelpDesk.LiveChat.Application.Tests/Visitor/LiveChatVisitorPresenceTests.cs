using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Localization;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

public class LiveChatVisitorPresenceTests
{
    [Fact]
    public async Task A_waiting_session_on_an_ai_inbox_shows_the_assistant_as_online()
    {
        var fixture = new Fixture(aiEnabled: true, initialHandoffMode: LiveChatInitialHandoffMode.StartWithAi);

        var transcript = await fixture.Visitor.GetVisitorTranscriptAsync(fixture.ChatSessionId, fixture.VisitorToken);

        transcript.Agent.IsAi.ShouldBeTrue();
        transcript.Agent.PresenceStatus.ShouldBe((int)LiveChatOperatorPresenceStatus.Online);
    }

    [Fact]
    public async Task A_waiting_session_without_ai_shows_the_team_as_offline_when_nobody_is_online()
    {
        var fixture = new Fixture(aiEnabled: false, initialHandoffMode: LiveChatInitialHandoffMode.StartWithQueue);

        var transcript = await fixture.Visitor.GetVisitorTranscriptAsync(fixture.ChatSessionId, fixture.VisitorToken);

        transcript.Agent.IsAi.ShouldBeFalse();
        transcript.Agent.PresenceStatus.ShouldBe((int)LiveChatOperatorPresenceStatus.Offline);
    }

    private sealed class Fixture
    {
        public Guid ChatSessionId { get; } = Guid.NewGuid();
        public string VisitorToken { get; } = Guid.NewGuid().ToString("N");
        public LiveChatVisitorAppService Visitor { get; }

        public Fixture(bool aiEnabled, LiveChatInitialHandoffMode initialHandoffMode)
        {
            var tenantId = Guid.NewGuid();
            var profile = new LiveChatSessionProfile(
                Guid.NewGuid(),
                ChatSessionId,
                Guid.NewGuid(),
                Guid.NewGuid(),
                isAnonymous: true,
                visitorDisplayName: "Visitor",
                tenantId: tenantId);

            var tenant = Substitute.For<ICurrentTenant>();
            tenant.Id.Returns(tenantId);
            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns((Guid?)null);

            var participants = Substitute.For<IChatParticipantRepository>();
            participants.IsParticipantAsync(
                    ChatSessionId,
                    Arg.Any<Guid?>(),
                    VisitorToken,
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var sessions = Substitute.For<ILiveChatSessionProfileRepository>();
            sessions.FindByChatSessionIdAsync(ChatSessionId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(profile);

            var chat = Substitute.For<ILiveChatChatIntegration>();
            chat.ExportTranscriptAsync(ChatSessionId, false, Arg.Any<CancellationToken>())
                .Returns(new ChatTranscriptDto
                {
                    Session = new ChatSessionDto { Id = ChatSessionId, TenantId = tenantId },
                    Messages = []
                });

            var inboxes = Substitute.For<ILiveChatInboxResolver>();
            inboxes.FindByIdAsync(profile.InboxId, Arg.Any<CancellationToken>())
                .Returns(new LiveChatInboxPolicy
                {
                    InboxId = profile.InboxId,
                    ProjectId = profile.ProjectId,
                    AllowAnonymous = true,
                    RequireContactBeforeChat = false,
                    AiEnabled = aiEnabled,
                    InitialHandoffMode = initialHandoffMode,
                    AllowOperatorToAiHandoff = aiEnabled,
                    AllowAiToOperatorHandoff = true,
                    AllowCreateTicket = false,
                    AutoCreateTicketOnClose = false
                });

            var presenceRepository = Substitute.For<IOperatorPresenceRepository>();
            presenceRepository.GetPotentiallyOnlineAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns([]);

            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));

            var access = new LiveChatVisitorAccessChecker(
                participants,
                user,
                tenant,
                Substitute.For<IPermissionChecker>());

            Visitor = new LiveChatVisitorAppService(
                inboxes,
                Substitute.For<ILiveChatSessionStarter>(),
                sessions,
                chat,
                Substitute.For<LiveChatPresenceService>(presenceRepository),
                presenceRepository,
                Substitute.For<IIdentityUserIntegrationService>(),
                localizer,
                Substitute.For<ILogger<LiveChatVisitorAppService>>(),
                access,
                participants);

            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 10, 10, 14, 30, 0, DateTimeKind.Utc));
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            Visitor.LazyServiceProvider = lazy;
        }
    }
}
