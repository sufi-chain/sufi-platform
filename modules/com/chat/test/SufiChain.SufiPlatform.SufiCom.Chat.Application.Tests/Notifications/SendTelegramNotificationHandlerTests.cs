using System.Linq.Expressions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Notifications;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Notifications;

public class SendTelegramNotificationHandlerTests
{
    [Fact]
    public void A_linked_contact_matches_its_telegram_session()
    {
        var contactId = Guid.NewGuid();
        var session = new ChatSession(
            Guid.NewGuid(),
            null,
            "Ada",
            AccessMode.PublicAnonymous,
            ConversationKind.Support,
            ChannelOrigin.TelegramUser,
            new ChannelSessionConnectorMetadata
            {
                ConnectorName = ChannelNames.TelegramUser,
                ExternalThreadId = "-100",
                ExternalParticipantAddress = "-100",
                ConnectionId = Guid.NewGuid()
            });
        session.AssignContact(contactId);

        TelegramSessionMatch.IsMatch(session, contactId, "99").ShouldBeTrue();
        TelegramSessionMatch.IsMatch(session, Guid.NewGuid(), "99").ShouldBeFalse();
        TelegramSessionMatch.IsMatch(session, Guid.Empty, "-100").ShouldBeTrue();
    }

    [Fact]
    public async Task Missing_thread_is_skipped_and_does_not_dispatch()
    {
        var sessions = Substitute.For<IChatSessionRepository>();
        sessions.FindTelegramSessionAsync(
                Arg.Any<Guid?>(),
                Arg.Any<Guid>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns((ChatSession?)null);

        var audits = Substitute.For<IChannelMessageAuditRepository>();
        audits.GetListAsync(
                Arg.Any<Expression<Func<ChannelMessageAudit, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(new List<ChannelMessageAudit>());

        var auditManager = Substitute.For<ChannelMessageAuditManager>(
            audits,
            Substitute.For<ILocalEventBus>());
        auditManager.CreateSkippedAsync(
                Arg.Any<Guid>(),
                Arg.Any<NotificationChannels>(),
                Arg.Any<string>(),
                Arg.Any<Guid?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(call => new ChannelMessageAudit(
                Guid.NewGuid(),
                call.ArgAt<Guid>(0),
                NotificationChannels.Telegram,
                ChannelMessageAuditState.Skipped));

        var dispatcher = Substitute.For<ChatOutboundMessageDispatcher>(
            Substitute.For<IChannelConnectorRegistry>(),
            sessions,
            Substitute.For<IChatMessageRepository>());
        var messages = Substitute.For<ChatMessageManager>(
            Substitute.For<IChatMessageRepository>(),
            Substitute.For<IChatParticipantRepository>(),
            sessions);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());

        var handler = new SendTelegramNotificationHandler(
            tenant,
            sessions,
            messages,
            dispatcher,
            auditManager,
            audits);

        await handler.HandleEventAsync(new SendTelegramNotificationEto
        {
            NotificationId = Guid.NewGuid(),
            ContactId = Guid.NewGuid(),
            TelegramUserId = "99",
            Body = "Hello"
        });

        await dispatcher.DidNotReceive().TryDispatchAsync(
            Arg.Any<ChatSession>(),
            Arg.Any<ChatMessage>(),
            Arg.Any<CancellationToken>());
        await auditManager.Received(1).CreateSkippedAsync(
            Arg.Any<Guid>(),
            NotificationChannels.Telegram,
            SendTelegramNotificationHandler.MissingThreadReason,
            Arg.Any<Guid?>(),
            "99",
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            "TelegramThreadMissing",
            Arg.Any<CancellationToken>());
    }
}
