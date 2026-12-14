using System.Reflection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Integration;

/// <summary>
/// sufi-chain#531: a tenant principal with no tenantid claim still owns the playground session it creates.
/// ABP's audit setter skips CreatorId when the user tenant and the entity tenant differ, so the session
/// must be stamped with <see cref="ChatSession.AssignCreator"/> before insert.
/// </summary>
public class OwnedPlaygroundSessionCreatorTests
{
    [Fact]
    public async Task Tenant_user_without_a_tenant_claim_owns_the_created_playground_session()
    {
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var userId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var assistantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var harness = new Harness(tenantId, userId);

        var created = await harness.Service.CreateOwnedPlaygroundSessionAsync(
            new CreateOwnedPlaygroundSessionInput
            {
                AssistantId = assistantId,
                Title = "Playground"
            });

        harness.CreatorIdAtInsert.ShouldBe(userId);
        harness.TenantIdAtInsert.ShouldBe(tenantId);
        harness.CurrentUser.TenantId.ShouldBeNull();
        created.CreatorId.ShouldBe(userId);
        created.TenantId.ShouldBe(tenantId);
        created.AssistantId.ShouldBe(assistantId);
        created.Origin.ShouldBe(ChatSessionOrigin.HooshvarePlayground);
        created.IsExternallyOrchestrated.ShouldBeTrue();

        var opened = await harness.Service.GetOwnedSessionAsync(created.Id);
        opened.Id.ShouldBe(created.Id);
        opened.CreatorId.ShouldBe(userId);

        harness.Participants.Count.ShouldBe(1);
        harness.Participants[0].UserId.ShouldBe(userId);
        harness.Participants[0].TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public async Task Another_user_still_cannot_open_that_session()
    {
        var harness = new Harness(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));

        var created = await harness.Service.CreateOwnedPlaygroundSessionAsync(
            new CreateOwnedPlaygroundSessionInput
            {
                AssistantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                Title = "Playground"
            });

        harness.CurrentUser.Id.Returns(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));

        await Should.ThrowAsync<AbpAuthorizationException>(() => harness.Service.GetOwnedSessionAsync(created.Id));
    }

    [Fact]
    public async Task Tenant_admin_can_open_a_playground_session_when_creator_was_not_stamped()
    {
        var userId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var harness = new Harness(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            userId);
        var created = await harness.Service.CreateOwnedPlaygroundSessionAsync(
            new CreateOwnedPlaygroundSessionInput
            {
                AssistantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                Title = "Playground"
            });

        ClearCreator(harness.StoredSession(created.Id));

        var opened = await harness.Service.GetOwnedSessionAsync(created.Id);

        opened.CreatorId.ShouldBe(userId);
        harness.StoredSession(created.Id).CreatorId.ShouldBe(userId);
    }

    [Fact]
    public async Task Another_user_cannot_open_a_session_whose_creator_was_not_stamped()
    {
        var harness = new Harness(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
        var created = await harness.Service.CreateOwnedPlaygroundSessionAsync(
            new CreateOwnedPlaygroundSessionInput
            {
                AssistantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                Title = "Playground"
            });

        ClearCreator(harness.StoredSession(created.Id));
        harness.CurrentUser.Id.Returns(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));

        await Should.ThrowAsync<AbpAuthorizationException>(() => harness.Service.GetOwnedSessionAsync(created.Id));
    }

    private static void ClearCreator(ChatSession session)
    {
        var property = session.GetType().GetProperty(nameof(ChatSession.CreatorId));
        property.ShouldNotBeNull();
        property!.SetValue(session, null);
    }

    private sealed class Harness
    {
        private readonly List<ChatSession> _sessions = [];

        public Harness(Guid tenantId, Guid userId)
        {
            CurrentUser = Substitute.For<ICurrentUser>();
            CurrentUser.IsAuthenticated.Returns(true);
            CurrentUser.Id.Returns(userId);
            CurrentUser.TenantId.Returns((Guid?)null);

            var currentTenant = Substitute.For<ICurrentTenant>();
            currentTenant.Id.Returns(tenantId);
            currentTenant.IsAvailable.Returns(true);

            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 10, 27, 12, 0, 0, DateTimeKind.Utc));
            var auditSetter = new AuditPropertySetter(CurrentUser, currentTenant, clock);

            var sessionRepository = Substitute.For<IChatSessionRepository>();
            sessionRepository
                .InsertAsync(Arg.Any<ChatSession>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var session = call.Arg<ChatSession>();
                    auditSetter.SetCreationProperties(session);
                    CreatorIdAtInsert = session.CreatorId;
                    TenantIdAtInsert = session.TenantId;
                    _sessions.Add(session);
                    return session;
                });
            sessionRepository
                .GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => _sessions.Single(session => session.Id == call.Arg<Guid>()));
            sessionRepository
                .UpdateAsync(Arg.Any<ChatSession>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<ChatSession>());

            var participantRepository = Substitute.For<IChatParticipantRepository>();
            participantRepository
                .InsertAsync(Arg.Any<ChatParticipant>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var participant = call.Arg<ChatParticipant>();
                    Participants.Add(participant);
                    return participant;
                });
            participantRepository
                .GetListBySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(call => Participants.Where(participant => participant.SessionId == call.Arg<Guid>()).ToList());
            participantRepository
                .IsParticipantAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var sessionId = call.ArgAt<Guid>(0);
                    var userId = call.ArgAt<Guid?>(1);
                    return Participants.Any(participant => participant.SessionId == sessionId && participant.UserId == userId);
                });

            var bus = Substitute.For<IDistributedEventBus>();
            bus.PublishAsync(Arg.Any<ChatSessionCreatedEto>(), Arg.Any<bool>(), Arg.Any<bool>())
                .Returns(Task.CompletedTask);

            var mapper = new ChatApplicationMapper();
            var enricher = Substitute.For<IChatSessionDtoEnricher>();
            enricher
                .EnrichAsync(Arg.Any<ChatSession>(), Arg.Any<List<ChatParticipant>>())
                .Returns(call => mapper.ToDto(call.Arg<ChatSession>(), call.Arg<List<ChatParticipant>>()));

            var sessionManager = new ChatSessionManager(sessionRepository, participantRepository);
            Service = new ChatIntegrationService(
                Substitute.For<IChatSessionAppService>(),
                Substitute.For<IChatMessageAppService>(),
                sessionRepository,
                Substitute.For<IChatMessageRepository>(),
                participantRepository,
                sessionManager,
                new ChatMessageManager(
                    Substitute.For<IChatMessageRepository>(),
                    participantRepository,
                    sessionRepository),
                enricher,
                mapper,
                new NullChatRealtimeNotifier(),
                bus,
                Substitute.For<IChatAssistantTranscriptWriter>());

            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(CurrentUser);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(currentTenant);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(SimpleGuidGenerator.Instance);
            lazy.LazyGetService(Arg.Any<IGuidGenerator>())
                .Returns(call => call.Arg<IGuidGenerator>());
            Service.LazyServiceProvider = lazy;
            sessionManager.LazyServiceProvider = lazy;
        }

        public ICurrentUser CurrentUser { get; }

        public ChatIntegrationService Service { get; }

        public List<ChatParticipant> Participants { get; } = [];

        public Guid? CreatorIdAtInsert { get; private set; }

        public Guid? TenantIdAtInsert { get; private set; }

        public ChatSession StoredSession(Guid id) => _sessions.Single(session => session.Id == id);
    }
}
