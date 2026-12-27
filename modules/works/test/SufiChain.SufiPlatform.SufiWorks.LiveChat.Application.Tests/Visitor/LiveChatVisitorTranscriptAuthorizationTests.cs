using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

public class LiveChatVisitorTranscriptAuthorizationTests
{
    [Fact]
    public async Task A_visitor_session_transcript_omits_an_internal_note()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);
        fixture.Chat.ExportTranscriptAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new ChatTranscriptDto
            {
                Messages =
                [
                    new ChatMessageDto
                    {
                        Id = Guid.NewGuid(),
                        Body = "hello from the visitor",
                        IsInternal = false
                    },
                    new ChatMessageDto
                    {
                        Id = Guid.NewGuid(),
                        Body = "agent-only-note-hdt17",
                        IsInternal = true
                    }
                ]
            });

        var transcript = await fixture.Service.GetVisitorTranscriptAsync(fixture.ChatSessionId, fixture.VisitorToken);

        transcript.Messages.Select(message => message.Body).ShouldBe(new[] { "hello from the visitor" });
        JsonSerializer.Serialize(transcript).ShouldNotContain("agent-only-note-hdt17");
        await fixture.Chat.Received().ExportTranscriptAsync(
            fixture.ChatSessionId,
            false,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Owning_anonymous_visitor_can_read_the_transcript()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);

        var transcript = await fixture.Service.GetVisitorTranscriptAsync(fixture.ChatSessionId, fixture.VisitorToken);

        transcript.ChatSessionId.ShouldBe(fixture.ChatSessionId);
        transcript.Messages.Single().Body.ShouldBe("private reply");
        await fixture.Chat.Received(1).ExportTranscriptAsync(
            fixture.ChatSessionId,
            false,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anonymous_transcript_omits_audit_and_user_ids()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);
        var creatorId = Guid.NewGuid();
        var modifierId = Guid.NewGuid();
        var deleterId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        fixture.Chat.ExportTranscriptAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new ChatTranscriptDto
            {
                Messages =
                [
                    new ChatMessageDto
                    {
                        Body = "hello visitor",
                        CreatorId = creatorId,
                        LastModifierId = modifierId,
                        DeleterId = deleterId,
                        SenderUserId = senderId,
                        TenantId = tenantId
                    }
                ]
            });

        var transcript = await fixture.Service.GetVisitorTranscriptAsync(fixture.ChatSessionId, fixture.VisitorToken);
        transcript.Messages.Single().Body.ShouldBe("hello visitor");

        var json = JsonSerializer.Serialize(transcript, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        foreach (var name in new[] { "CreatorId", "LastModifierId", "DeleterId", "IsDeleted", "DeletionTime", "TenantId", "SenderUserId" })
        {
            typeof(LiveChatVisitorMessageDto).GetProperty(name).ShouldBeNull();
            json.ShouldNotContain($"\"{JsonNamingPolicy.CamelCase.ConvertName(name)}\"");
        }

        foreach (var id in new[] { creatorId, modifierId, deleterId, senderId, tenantId })
        {
            json.ShouldNotContain(id.ToString());
        }
    }

    [Fact]
    public async Task Owning_authenticated_visitor_can_read_without_a_token()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        fixture.AsUser(userId);
        fixture.AddOwner(userId: userId);

        var transcript = await fixture.Service.GetVisitorTranscriptAsync(fixture.ChatSessionId, visitorToken: null);

        transcript.Messages.Single().Body.ShouldBe("private reply");
    }

    [Fact]
    public async Task Another_visitor_token_cannot_read_the_transcript()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);

        await fixture.DenyTranscriptAsync(visitorToken: "someone-elses-token");
    }

    [Fact]
    public async Task Chat_session_id_is_not_a_visitor_token()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);

        await fixture.DenyTranscriptAsync(visitorToken: fixture.ChatSessionId.ToString("N"));
        await fixture.DenyTranscriptAsync(visitorToken: fixture.ChatSessionId.ToString("D"));
    }

    [Fact]
    public async Task Authenticated_non_owner_cannot_use_another_visitors_token()
    {
        var fixture = new Fixture();
        fixture.AsUser(Guid.NewGuid());
        fixture.AddOwner(fixture.VisitorToken);

        await fixture.DenyTranscriptAsync(fixture.VisitorToken);
    }

    [Fact]
    public async Task Agent_with_transcript_permission_in_the_same_tenant_can_read()
    {
        var fixture = new Fixture();
        fixture.AsUser(Guid.NewGuid());
        fixture.GrantTranscriptPermission();
        fixture.AddOwner(fixture.VisitorToken);

        var transcript = await fixture.Service.GetVisitorTranscriptAsync(fixture.ChatSessionId, visitorToken: null);

        transcript.Messages.Single().Body.ShouldBe("private reply");
    }

    [Fact]
    public async Task Agent_without_transcript_permission_cannot_read()
    {
        var fixture = new Fixture();
        fixture.AsUser(Guid.NewGuid());
        fixture.AddOwner(fixture.VisitorToken);

        await fixture.DenyTranscriptAsync(visitorToken: null);
        await fixture.Permissions.Received().IsGrantedAsync(LiveChatPermissions.ViewTranscripts);
    }

    [Fact]
    public async Task Cross_tenant_agent_with_permission_cannot_read()
    {
        var fixture = new Fixture();
        fixture.AsUser(Guid.NewGuid());
        fixture.GrantTranscriptPermission();
        fixture.AddOwner(fixture.VisitorToken);
        fixture.MoveSessionToAnotherTenant();

        await fixture.DenyTranscriptAsync(fixture.VisitorToken);
        await fixture.Permissions.DidNotReceive().IsGrantedAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Cross_tenant_owner_cannot_read()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);
        fixture.MoveSessionToAnotherTenant();

        await fixture.DenyTranscriptAsync(fixture.VisitorToken);
    }

    [Fact]
    public async Task Missing_session_and_forbidden_caller_return_the_same_error()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);
        var missing = await Should.ThrowAsync<BusinessException>(() =>
            fixture.Service.GetVisitorTranscriptAsync(Guid.NewGuid(), fixture.VisitorToken));
        var forbidden = await Should.ThrowAsync<BusinessException>(() =>
            fixture.Service.GetVisitorTranscriptAsync(fixture.ChatSessionId, "other-visitor"));

        missing.Code.ShouldBe(LiveChatErrorCodes.SessionNotFound);
        forbidden.Code.ShouldBe(missing.Code);
        await fixture.Chat.DidNotReceive().ExportTranscriptAsync(
            Arg.Any<Guid>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Another_visitor_cannot_send_or_trigger_a_transcript_export()
    {
        var fixture = new Fixture();
        fixture.AddOwner(fixture.VisitorToken);

        var error = await Should.ThrowAsync<BusinessException>(() => fixture.Service.SendVisitorMessageAsync(
            new SendVisitorMessageInput
            {
                ChatSessionId = fixture.ChatSessionId,
                Body = "hello",
                AnonymousVisitorId = "other-visitor"
            }));

        error.Code.ShouldBe(LiveChatErrorCodes.SessionNotFound);
        await fixture.Chat.DidNotReceive().ExportTranscriptAsync(
            Arg.Any<Guid>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        await fixture.Chat.DidNotReceive().PostVisitorMessageAsync(
            Arg.Any<Guid>(),
            Arg.Any<string>(),
            Arg.Any<string?>(),
            Arg.Any<IReadOnlyCollection<Guid>?>(),
            Arg.Any<ChatMessageMetadataModel?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    private sealed class Fixture
    {
        public Guid TenantId { get; } = Guid.NewGuid();
        public Guid ChatSessionId { get; } = Guid.NewGuid();
        public string VisitorToken { get; } = Guid.NewGuid().ToString("N");
        public IPermissionChecker Permissions { get; } = Substitute.For<IPermissionChecker>();
        public ILiveChatChatIntegration Chat { get; } = Substitute.For<ILiveChatChatIntegration>();
        public LiveChatSessionProfile Profile { get; }
        public LiveChatVisitorAppService Service { get; }

        private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
        private readonly ICurrentTenant _tenant = Substitute.For<ICurrentTenant>();
        private readonly IChatParticipantRepository _participants = Substitute.For<IChatParticipantRepository>();
        private readonly List<(Guid? UserId, string? Token)> _owners = [];

        public Fixture()
        {
            _tenant.Id.Returns(TenantId);
            _user.Id.Returns((Guid?)null);
            _user.IsAuthenticated.Returns(false);
            Permissions.IsGrantedAsync(Arg.Any<string>()).Returns(false);
            _participants.IsParticipantAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<string?>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var sessionId = call.ArgAt<Guid>(0);
                    if (sessionId != ChatSessionId)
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
                           _owners.Any(owner => owner.Token == token);
                });

            Profile = new LiveChatSessionProfile(
                Guid.NewGuid(),
                ChatSessionId,
                Guid.NewGuid(),
                Guid.NewGuid(),
                isAnonymous: true,
                visitorDisplayName: "Visitor",
                tenantId: TenantId);
            Profile.GiveToAi(Guid.NewGuid(), LiveChatHandoffReason.GivenToAi, DateTime.UtcNow);

            var sessions = Substitute.For<ILiveChatSessionProfileRepository>();
            sessions.FindByChatSessionIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.ArgAt<Guid>(0) == ChatSessionId ? Profile : null);

            Chat.ExportTranscriptAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(new ChatTranscriptDto
                {
                    Messages = [new ChatMessageDto { Body = "private reply" }]
                });

            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));

            var access = new LiveChatVisitorAccessChecker(_participants, _user, _tenant, Permissions);
            Service = new LiveChatVisitorAppService(
                Substitute.For<ILiveChatInboxResolver>(),
                Substitute.For<ILiveChatSessionStarter>(),
                sessions,
                Chat,
                Substitute.For<LiveChatPresenceService>(Substitute.For<IOperatorPresenceRepository>()),
                Substitute.For<IOperatorPresenceRepository>(),
                Substitute.For<IIdentityUserIntegrationService>(),
                localizer,
                Substitute.For<ILogger<LiveChatVisitorAppService>>(),
                access,
                _participants);
        }

        public void AsUser(Guid userId)
        {
            _user.Id.Returns(userId);
            _user.IsAuthenticated.Returns(true);
        }

        public void GrantTranscriptPermission()
        {
            Permissions.IsGrantedAsync(LiveChatPermissions.ViewTranscripts).Returns(true);
        }

        public void AddOwner(string? token = null, Guid? userId = null)
        {
            _owners.Add((userId, token));
        }

        public void MoveSessionToAnotherTenant()
        {
            _tenant.Id.Returns(Guid.NewGuid());
        }

        public async Task DenyTranscriptAsync(string? visitorToken)
        {
            var error = await Should.ThrowAsync<BusinessException>(() =>
                Service.GetVisitorTranscriptAsync(ChatSessionId, visitorToken));
            error.Code.ShouldBe(LiveChatErrorCodes.SessionNotFound);
            await Chat.DidNotReceive().ExportTranscriptAsync(
                Arg.Any<Guid>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>());
        }
    }
}
