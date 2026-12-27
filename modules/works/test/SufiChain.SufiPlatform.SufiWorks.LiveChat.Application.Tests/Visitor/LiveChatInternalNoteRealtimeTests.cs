using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

/// <summary>
/// sufi-chain#548: the LiveChat call site never broadcasts an internal note. The notifier also routes notes
/// to the operator-only group, but this guard means a future notifier change cannot push a note to the
/// visitor circuit that joins the public session group.
/// </summary>
public class LiveChatInternalNoteRealtimeTests
{
    [Fact]
    public async Task An_internal_operator_note_is_not_broadcast()
    {
        var fixture = new Fixture();

        await fixture.Integration.SendOperatorReplyAsync(
            fixture.ChatSessionId,
            Guid.NewGuid(),
            "internal note for the operator only",
            isInternal: true);

        await fixture.Notifier.DidNotReceiveWithAnyArgs().NotifyMessageSentAsync(default!);
        // The session change is still published: the note updates the conversation list for operators.
        await fixture.Notifier.Received(1).NotifySessionUpdatedAsync(Arg.Any<ChatSessionDto>());
    }

    [Fact]
    public async Task A_visitor_visible_operator_reply_is_broadcast()
    {
        var fixture = new Fixture();

        await fixture.Integration.SendOperatorReplyAsync(
            fixture.ChatSessionId,
            Guid.NewGuid(),
            "hello from the operator",
            isInternal: false);

        await fixture.Notifier.Received(1).NotifyMessageSentAsync(
            Arg.Is<ChatMessageDto>(message => message.IsInternal == false));
    }

    private sealed class Fixture
    {
        public Guid ChatSessionId { get; } = Guid.NewGuid();

        public IChatRealtimeNotifier Notifier { get; } = Substitute.For<IChatRealtimeNotifier>();

        public LiveChatChatIntegration Integration { get; }

        public Fixture()
        {
            var session = new ChatSession(
                ChatSessionId,
                Guid.NewGuid(),
                "visitor",
                AccessMode.PublicAnonymous,
                ConversationKind.Support,
                ChannelOrigin.Web);

            var sessionRepository = Substitute.For<IChatSessionRepository>();
            sessionRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(session);

            var messageManager = Substitute.For<ChatMessageManager>(
                Substitute.For<IChatMessageRepository>(),
                Substitute.For<IChatParticipantRepository>(),
                sessionRepository);

            // Echo the requested internal flag onto the persisted message, which is what the caller inspects.
            messageManager.SendAsync(
                    Arg.Any<ChatSession>(),
                    Arg.Any<string>(),
                    Arg.Any<ChatMessageSenderKind>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<string?>(),
                    Arg.Any<bool>(),
                    Arg.Any<bool>(),
                    Arg.Any<ChatMessageMetadataModel?>(),
                    Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>(),
                    Arg.Any<IEnumerable<Guid>?>(),
                    Arg.Any<ChannelMessageConnectorMetadata?>())
                .Returns(call =>
                {
                    var isInternal = call.ArgAt<bool>(5);
                    var message = new ChatMessage(
                        Guid.NewGuid(),
                        session.TenantId,
                        ChatSessionId,
                        call.ArgAt<string>(1),
                        call.ArgAt<ChatMessageSenderKind>(2),
                        isInternal: isInternal);
                    return message;
                });

            Notifier.NotifySessionUpdatedAsync(Arg.Any<ChatSessionDto>()).Returns(Task.CompletedTask);
            Notifier.NotifyMessageSentAsync(Arg.Any<ChatMessageDto>()).Returns(Task.CompletedTask);

            Integration = new LiveChatChatIntegration(
                messageManager,
                Substitute.For<ChatSessionManager>(
                    Substitute.For<IChatSessionRepository>(),
                    Substitute.For<IChatParticipantRepository>()),
                sessionRepository,
                Substitute.For<IChatParticipantRepository>(),
                Substitute.For<IChatMessageRepository>(),
                Substitute.For<IConversationLinkRepository>(),
                Substitute.For<IConversationLinkAppService>(),
                Substitute.For<ILiveChatSessionProfileRepository>(),
                CreateMapper(),
                Substitute.For<ChatOutboundMessageDispatcher>(
                    Substitute.For<IChannelConnectorRegistry>(),
                    sessionRepository,
                    Substitute.For<IChatMessageRepository>()),
                Notifier,
                Substitute.For<IDistributedEventBus>(),
                Substitute.For<IChatUsageGuard>())
            {
                LazyServiceProvider = CreateLazyProvider()
            };
        }

        private static IAbpLazyServiceProvider CreateLazyProvider()
        {
            var guidGenerator = Substitute.For<IGuidGenerator>();
            guidGenerator.Create().Returns(_ => Guid.NewGuid());

            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 10, 26, 10, 0, 0, DateTimeKind.Utc));

            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guidGenerator);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            return lazy;
        }

        private static ChatApplicationMapper CreateMapper()
        {
            var mapper = Substitute.For<ChatApplicationMapper>();
            mapper.ToDto(Arg.Any<ChatMessage>())
                .Returns(call =>
                {
                    var message = call.Arg<ChatMessage>();
                    return new ChatMessageDto
                    {
                        Id = message.Id,
                        SessionId = message.SessionId,
                        Body = message.Body,
                        SenderKind = message.SenderKind,
                        IsInternal = message.IsInternal
                    };
                });
            mapper.ToDto(Arg.Any<ChatSession>(), Arg.Any<List<ChatParticipant>?>())
                .Returns(call => new ChatSessionDto { Id = call.Arg<ChatSession>().Id });
            return mapper;
        }
    }
}
