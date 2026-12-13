using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Automation;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

public class LiveChatVisitorCultureStampTests
{
    [Fact]
    public async Task StartSession_En_StampsVisitorCulture()
    {
        var tenantId = Guid.NewGuid();
        var inboxId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var created = new ChatSession(
            Guid.NewGuid(),
            tenantId,
            "Visitor",
            AccessMode.PublicAnonymous,
            ConversationKind.Support,
            ChannelOrigin.Widget);

        var sessions = Substitute.For<IChatSessionRepository>();
        var participants = Substitute.For<IChatParticipantRepository>();
        var manager = Substitute.For<ChatSessionManager>(sessions, participants);
        manager.CreateAsync(
                Arg.Any<string?>(),
                Arg.Any<AccessMode>(),
                Arg.Any<ConversationKind>(),
                Arg.Any<ChannelOrigin>(),
                Arg.Any<ChannelSessionConnectorMetadata?>())
            .Returns(created);
        sessions.InsertAsync(Arg.Any<ChatSession>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<ChatSession>());
        participants.InsertAsync(Arg.Any<ChatParticipant>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<ChatParticipant>());
        participants.GetListBySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var usage = Substitute.For<IChatUsageGuard>();
        usage.CheckCanStartSessionAsync(Arg.Any<ChatStartSessionContext>(), Arg.Any<CancellationToken>())
            .Returns(ChatUsageCheckResult.Allowed());

        var realtime = Substitute.For<IChatRealtimeNotifier>();
        realtime.NotifySessionUpdatedAsync(Arg.Any<ChatSessionDto>())
            .Returns(Task.CompletedTask);
        realtime.NotifyOperatorQueueChangedAsync().Returns(Task.CompletedTask);

        var bus = Substitute.For<IDistributedEventBus>();
        var inboxes = Substitute.For<ILiveChatInboxResolver>();
        inboxes.FindByEmbedTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new LiveChatInboxPolicy
            {
                InboxId = inboxId,
                ProjectId = projectId,
                TenantId = tenantId,
                AllowAnonymous = true,
                RequireContactBeforeChat = false,
                AiEnabled = true,
                InitialHandoffMode = LiveChatInitialHandoffMode.StartWithQueue,
                AllowOperatorToAiHandoff = true,
                AllowAiToOperatorHandoff = true,
                AllowCreateTicket = false,
                AutoCreateTicketOnClose = false
            });

        var profiles = Substitute.For<ILiveChatSessionProfileRepository>();
        profiles.InsertAsync(Arg.Any<LiveChatSessionProfile>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<LiveChatSessionProfile>());

        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns((Guid?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
        lazy.LazyGetRequiredService<IClock>().Returns(clock);
        lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guids);
        lazy.LazyGetRequiredService<ILoggerFactory>().Returns(NullLoggerFactory.Instance);

        var starter = new LiveChatSessionStarter(
            manager,
            sessions,
            participants,
            usage,
            realtime,
            bus,
            inboxes,
            profiles,
            Substitute.For<ILiveChatHandoffOrchestrator>())
        {
            LazyServiceProvider = lazy
        };

        await starter.StartForVisitorAsync(
            "embed-token",
            "Visitor",
            isAnonymous: true,
            anonymousVisitorId: "visitor-en",
            visitorCulture: "en-US",
            forceWaitingHandoff: true);

        created.ExtraProperties[LiveChatConsts.LiveChatVisitorCultureKey].ShouldBe("en");
        created.ExtraProperties[LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey].ShouldBe("en");
    }
}
