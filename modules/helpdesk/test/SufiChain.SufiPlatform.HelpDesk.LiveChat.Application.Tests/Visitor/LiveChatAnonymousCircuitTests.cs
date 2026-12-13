using System.Reflection;
using Microsoft.AspNetCore.Components.Server.Circuits;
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
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

public class LiveChatAnonymousCircuitTests
{
    [Fact]
    public async Task First_contact_submit_resolves_the_inbox_on_a_later_circuit_activity()
    {
        var fixture = new Fixture();
        await fixture.OpenCircuitAndDropRequestTenantAsync();

        await fixture.DispatchAsync(async () =>
        {
            var contact = await fixture.Visitor.SubmitVisitorContactAsync(new SubmitVisitorContactInput
            {
                EmbedToken = fixture.EmbedToken,
                FirstName = "Ada",
                Surname = "Lovelace",
                PhoneNumber = "09120000000"
            });

            contact.DisplayName.ShouldBe("Ada Lovelace");
            contact.ContactId.ShouldNotBe(Guid.Empty);
        });
    }

    [Fact]
    public async Task Anonymous_visitor_message_and_operator_reply_round_trip()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);
        fixture.Profile.AssignToOperator(Guid.NewGuid(), LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);
        await fixture.OpenCircuitAndDropRequestTenantAsync();

        await fixture.DispatchAsync(async () =>
        {
            var visitorSent = await fixture.Visitor.SendVisitorMessageAsync(new SendVisitorMessageInput
            {
                ChatSessionId = fixture.ChatSessionId,
                Body = "hello from the visitor",
                AnonymousVisitorId = fixture.VisitorToken
            });

            visitorSent.Id.ShouldNotBe(Guid.Empty);
            visitorSent.Body.ShouldBe("hello from the visitor");
            visitorSent.SenderKind.ShouldBe(ChatMessageSenderKind.Visitor);

            var operatorSent = await fixture.Sessions.SendOperatorReplyAsync(fixture.Profile.Id, new SendOperatorReplyInput
            {
                Body = "hello from the operator"
            });

            operatorSent.Id.ShouldNotBe(Guid.Empty);
            operatorSent.Body.ShouldBe("hello from the operator");
            operatorSent.SenderKind.ShouldBe(ChatMessageSenderKind.Operator);

            var transcript = await fixture.Visitor.GetVisitorTranscriptAsync(
                fixture.ChatSessionId,
                fixture.VisitorToken);

            transcript.Messages.Select(message => message.Body).ShouldBe(new[]
            {
                "hello from the visitor",
                "hello from the operator"
            });
        });
    }

    private sealed class Fixture
    {
        public Guid TenantId { get; } = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        public Guid ChatSessionId { get; } = Guid.NewGuid();
        public string EmbedToken { get; } = "embed-token";
        public string VisitorToken { get; } = Guid.NewGuid().ToString("N");
        public LiveChatSessionProfile Profile { get; }
        public LiveChatVisitorAppService Visitor { get; }
        public LiveChatSessionAppService Sessions { get; }

        private readonly StackTenant _tenant = new();
        private readonly LiveChatVisitorTenantCircuitHandler _handler;
        private readonly List<ChatMessageDto> _messages = [];
        private readonly List<(Guid? UserId, string? Token)> _owners = [];

        public Fixture()
        {
            _handler = new LiveChatVisitorTenantCircuitHandler(_tenant);
            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns((Guid?)null);
            user.IsAuthenticated.Returns(false);

            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 10, 10, 14, 30, 0, DateTimeKind.Utc));

            var bridge = Substitute.For<ILiveChatCrmInvitationBridgeAppService>();
            bridge.CreateVisitorContactAsync(Arg.Any<CreateLiveChatVisitorContactInput>())
                .Returns(new LiveChatCrmInvitationContextDto
                {
                    ContactId = Guid.NewGuid(),
                    DisplayName = "Ada Lovelace",
                    FirstName = "Ada",
                    Surname = "Lovelace"
                });

            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            lazy.LazyGetService<ILiveChatCrmInvitationBridgeAppService>().Returns(bridge);

            var participants = Substitute.For<IChatParticipantRepository>();
            participants.IsParticipantAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<string?>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    if (call.ArgAt<Guid>(0) != ChatSessionId)
                    {
                        return false;
                    }

                    var userId = call.ArgAt<Guid?>(1);
                    var token = call.ArgAt<string?>(2);
                    if (userId.HasValue)
                    {
                        return _owners.Any(owner => owner.UserId == userId);
                    }

                    return !string.IsNullOrWhiteSpace(token) &&
                           _owners.Any(owner => string.Equals(owner.Token, token, StringComparison.Ordinal));
                });

            Profile = new LiveChatSessionProfile(
                Guid.NewGuid(),
                ChatSessionId,
                Guid.NewGuid(),
                Guid.NewGuid(),
                isAnonymous: true,
                visitorDisplayName: "Visitor",
                tenantId: TenantId);

            var sessionRepository = Substitute.For<ILiveChatSessionProfileRepository>();
            sessionRepository.FindByChatSessionIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.ArgAt<Guid>(0) == ChatSessionId && _tenant.Id == TenantId ? Profile : null);
            sessionRepository.GetAsync(Profile.Id).Returns(Profile);
            sessionRepository.UpdateAsync(Arg.Any<LiveChatSessionProfile>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<LiveChatSessionProfile>());

            var chat = Substitute.For<ILiveChatChatIntegration>();
            chat.PostVisitorMessageAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<string>(),
                    Arg.Any<string?>(),
                    Arg.Any<IReadOnlyCollection<Guid>?>(),
                    Arg.Any<ChatMessageMetadataModel?>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var message = new ChatMessageDto
                    {
                        Id = Guid.NewGuid(),
                        SessionId = ChatSessionId,
                        Body = call.ArgAt<string>(1),
                        SenderKind = ChatMessageSenderKind.Visitor
                    };
                    _messages.Add(message);
                    return message;
                });
            chat.SendOperatorReplyAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<Guid>(),
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<IReadOnlyCollection<Guid>?>(),
                    Arg.Any<ChatMessageMetadataModel?>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var message = new ChatMessageDto
                    {
                        Id = Guid.NewGuid(),
                        SessionId = ChatSessionId,
                        Body = call.ArgAt<string>(2),
                        SenderKind = ChatMessageSenderKind.Operator
                    };
                    _messages.Add(message);
                    return message;
                });
            chat.ExportTranscriptAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => new ChatTranscriptDto { Messages = _messages.ToList() });

            var inboxes = Substitute.For<ILiveChatInboxResolver>();
            inboxes.FindByEmbedTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    if (_tenant.Id != TenantId ||
                        !string.Equals(call.Arg<string>(), EmbedToken, StringComparison.Ordinal))
                    {
                        return null;
                    }

                    return new LiveChatInboxPolicy
                    {
                        InboxId = Profile.InboxId,
                        ProjectId = Profile.ProjectId,
                        AllowAnonymous = true,
                        RequireContactBeforeChat = true,
                        AiEnabled = false,
                        InitialHandoffMode = LiveChatInitialHandoffMode.StartWithQueue,
                        AllowOperatorToAiHandoff = false,
                        AllowAiToOperatorHandoff = true,
                        AllowCreateTicket = true,
                        AutoCreateTicketOnClose = false
                    };
                });

            var permissions = Substitute.For<IPermissionChecker>();
            permissions.IsGrantedAsync(Arg.Any<string>()).Returns(false);
            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
            var access = new LiveChatVisitorAccessChecker(participants, user, _tenant, permissions);
            var presence = Substitute.For<LiveChatPresenceService>(Substitute.For<IOperatorPresenceRepository>());
            presence.GetEffectiveStatusMapAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
                .Returns(new Dictionary<Guid, LiveChatOperatorPresenceStatus>());

            Visitor = new LiveChatVisitorAppService(
                inboxes,
                Substitute.For<ILiveChatSessionStarter>(),
                sessionRepository,
                chat,
                presence,
                Substitute.For<IOperatorPresenceRepository>(),
                Substitute.For<IIdentityUserIntegrationService>(),
                localizer,
                Substitute.For<ILogger<LiveChatVisitorAppService>>(),
                access,
                participants)
            {
                LazyServiceProvider = lazy
            };

            Sessions = new LiveChatSessionAppService(
                sessionRepository,
                Substitute.For<ILiveChatHandoffAuditRepository>(),
                Substitute.For<ILiveChatHandoffService>(),
                Substitute.For<ILiveChatQueueService>(),
                chat,
                Substitute.For<SufiChain.SufiPlatform.HelpDesk.Ai.IHelpDeskAiWorkspaceRuntimeResolver>(),
                Substitute.For<SufiChain.SufiPlatform.SufiCom.Chat.Realtime.IChatRealtimeNotifier>(),
                Substitute.For<ILiveChatSessionSweepService>())
            {
                LazyServiceProvider = lazy
            };
        }

        public void AddOwner(string token)
        {
            _owners.Add((null, token));
        }

        public async Task OpenCircuitAndDropRequestTenantAsync()
        {
            using (_tenant.Change(TenantId, "stage"))
            {
                await _handler.OnCircuitOpenedAsync(null!, CancellationToken.None);
            }

            _tenant.Id.ShouldBeNull();
        }

        public async Task DispatchAsync(Func<Task> activity)
        {
            var dispatch = _handler.CreateInboundActivityHandler(_ => activity());
            await dispatch(CreateInboundContext());
        }

        private static CircuitInboundActivityContext CreateInboundContext()
        {
            var constructor = typeof(CircuitInboundActivityContext).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null,
                [typeof(Func<Task>), typeof(Circuit)],
                modifiers: null);
            return (CircuitInboundActivityContext)constructor!.Invoke([(Func<Task>)(() => Task.CompletedTask), null]);
        }
    }

    private sealed class StackTenant : ICurrentTenant
    {
        private readonly Stack<(Guid? Id, string? Name)> _stack = new();

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _stack.Count == 0 ? null : _stack.Peek().Id;

        public string? Name => _stack.Count == 0 ? null : _stack.Peek().Name;

        public IDisposable Change(Guid? id, string? name = null)
        {
            _stack.Push((id, name));
            return new Popper(_stack);
        }

        private sealed class Popper : IDisposable
        {
            private readonly Stack<(Guid? Id, string? Name)> _stack;
            private bool _disposed;

            public Popper(Stack<(Guid? Id, string? Name)> stack)
            {
                _stack = stack;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (_stack.Count > 0)
                {
                    _stack.Pop();
                }
            }
        }
    }
}
