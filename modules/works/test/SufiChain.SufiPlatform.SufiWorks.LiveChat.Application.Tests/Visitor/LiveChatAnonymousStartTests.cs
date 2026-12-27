using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

public class LiveChatAnonymousStartTests
{
    [Fact]
    public async Task Anonymous_start_succeeds_with_ai_on_and_ai_off()
    {
        var aiOn = new Fixture(aiEnabled: true, handoff: LiveChatInitialHandoffMode.StartWithAi);
        var withAi = await aiOn.Service.StartSessionAsync(aiOn.StartInput());
        withAi.ChatSessionId.ShouldBe(aiOn.Profile.ChatSessionId);
        withAi.Agent.IsAi.ShouldBeTrue();
        aiOn.SeenTenantId.ShouldBe(aiOn.TenantId);

        var aiOff = new Fixture(aiEnabled: false, handoff: LiveChatInitialHandoffMode.StartWithQueue);
        var withoutAi = await aiOff.Service.StartSessionAsync(aiOff.StartInput());
        withoutAi.ChatSessionId.ShouldBe(aiOff.Profile.ChatSessionId);
        withoutAi.Agent.IsAi.ShouldBeFalse();
        aiOff.SeenTenantId.ShouldBe(aiOff.TenantId);
    }

    [Fact]
    public async Task Contact_form_start_reuses_one_contact_when_the_session_is_retried()
    {
        var fixture = new Fixture(aiEnabled: false, handoff: LiveChatInitialHandoffMode.StartWithQueue, requireContact: true);
        fixture.StarterThrows = true;

        await Should.ThrowAsync<InvalidOperationException>(() => fixture.Service.StartSessionAsync(fixture.ContactInput()));
        fixture.CreateCount.ShouldBe(1);

        fixture.StarterThrows = false;
        var first = await fixture.Service.StartSessionAsync(fixture.ContactInput());
        var second = await fixture.Service.StartSessionAsync(fixture.ContactInput());

        fixture.CreateCount.ShouldBe(3);
        first.ContactId.ShouldNotBeNull();
        second.ContactId.ShouldBe(first.ContactId);
        fixture.SeenTenantId.ShouldBe(fixture.TenantId);
    }

    private sealed class Fixture
    {
        public Fixture(bool aiEnabled, LiveChatInitialHandoffMode handoff, bool requireContact = false)
        {
            TenantId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
            var inboxId = Guid.NewGuid();
            var projectId = Guid.NewGuid();
            Profile = new LiveChatSessionProfile(
                Guid.NewGuid(),
                Guid.NewGuid(),
                inboxId,
                projectId,
                isAnonymous: true,
                visitorDisplayName: "Ada Lovelace",
                TenantId,
                HandoffMode.Waiting);

            var policy = new LiveChatInboxPolicy
            {
                InboxId = inboxId,
                ProjectId = projectId,
                TenantId = TenantId,
                AllowAnonymous = true,
                RequireContactBeforeChat = requireContact,
                AiEnabled = aiEnabled,
                InitialHandoffMode = handoff,
                AllowOperatorToAiHandoff = false,
                AllowAiToOperatorHandoff = true,
                AllowCreateTicket = true,
                AutoCreateTicketOnClose = false
            };

            var inboxes = Substitute.For<ILiveChatInboxResolver>();
            inboxes.FindByEmbedTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(policy);
            inboxes.FindByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(policy);

            var tenant = new StackTenant();
            Bridge = new ContactBridge();
            Starter = new RecordingStarter
            {
                Tenant = tenant,
                Profile = Profile,
                Throws = () => StarterThrows,
                Seen = id => SeenTenantId = id
            };

            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns((Guid?)null);
            user.IsAuthenticated.Returns(false);
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);
            var guid = Substitute.For<IGuidGenerator>();
            guid.Create().Returns(_ => Guid.NewGuid());
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guid);
            lazy.LazyGetService<ILiveChatCrmInvitationBridgeAppService>().Returns(Bridge);

            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
            var presence = Substitute.For<IOperatorPresenceRepository>();
            presence.GetPotentiallyOnlineAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns(new List<OperatorPresence>());

            Service = new LiveChatVisitorAppService(
                inboxes,
                Starter,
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
        }

        public Guid TenantId { get; }

        public LiveChatVisitorAppService Service { get; }

        public LiveChatSessionProfile Profile { get; }

        public Guid? SeenTenantId { get; private set; }

        public int CreateCount => Bridge.CreateCount;

        public bool StarterThrows { get; set; }

        private ContactBridge Bridge { get; }

        private RecordingStarter Starter { get; }

        public StartVisitorSessionInput StartInput() => new()
        {
            EmbedToken = "embed-token",
            AnonymousVisitorId = Guid.NewGuid().ToString("N")
        };

        public StartVisitorSessionInput ContactInput() => new()
        {
            EmbedToken = "embed-token",
            AnonymousVisitorId = Guid.NewGuid().ToString("N"),
            FirstName = "Ada",
            Surname = "Lovelace",
            PhoneNumber = "09120000000"
        };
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

            public Popper(Stack<(Guid? Id, string? Name)> stack) => _stack = stack;

            public void Dispose()
            {
                if (_stack.Count > 0)
                {
                    _stack.Pop();
                }
            }
        }
    }

    private sealed class ContactBridge : ILiveChatCrmInvitationBridgeAppService
    {
        private readonly Dictionary<string, Guid> _contacts = new(StringComparer.Ordinal);

        public int CreateCount { get; private set; }

        public Task<LiveChatCrmInvitationContextDto> CreateVisitorContactAsync(CreateLiveChatVisitorContactInput input)
        {
            CreateCount++;
            var phone = input.PhoneNumber ?? string.Empty;
            if (!_contacts.TryGetValue(phone, out var id))
            {
                id = Guid.NewGuid();
                _contacts[phone] = id;
            }

            return Task.FromResult(new LiveChatCrmInvitationContextDto
            {
                ContactId = id,
                DisplayName = $"{input.FirstName} {input.Surname}".Trim(),
                FirstName = input.FirstName,
                Surname = input.Surname,
                PhoneNumber = phone,
                InvitationToken = string.Empty
            });
        }

        public Task<LiveChatCrmInvitationContextDto> GetContactAsync(Guid contactId) =>
            Task.FromResult(new LiveChatCrmInvitationContextDto
            {
                ContactId = contactId,
                InvitationToken = string.Empty
            });

        public Task<LiveChatCrmInvitationContextDto> ValidateInvitationAsync(string invitationToken) =>
            throw new NotSupportedException();

        public Task SendInvitationForContactAsync(Guid contactId, string? embedTokenOverride = null) =>
            Task.CompletedTask;

        public Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(CreateLiveChatVisitorUserInput input) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingStarter : ILiveChatSessionStarter
    {
        public required ICurrentTenant Tenant { get; init; }

        public required LiveChatSessionProfile Profile { get; init; }

        public required Func<bool> Throws { get; init; }

        public required Action<Guid?> Seen { get; init; }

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
            Seen(Tenant.Id);
            if (Throws())
            {
                throw new InvalidOperationException("session");
            }

            return Task.FromResult(Profile);
        }
    }
}
