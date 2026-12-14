using System.Linq.Expressions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class EmptyAssistantSessionCleanupTests
{
    [Fact]
    public async Task Dry_run_counts_only_old_empty_assistant_sessions()
    {
        var now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
        var empty = Session(ConversationKind.Assistant, ChatSessionStatus.Open, now.AddHours(-2));
        var withMessages = Session(ConversationKind.Assistant, ChatSessionStatus.Open, now.AddHours(-3));
        var support = Session(ConversationKind.Support, ChatSessionStatus.Open, now.AddHours(-5));
        var direct = Session(ConversationKind.Direct, ChatSessionStatus.Open, now.AddHours(-5));
        var group = Session(ConversationKind.Group, ChatSessionStatus.Open, now.AddHours(-5));
        var email = Session(ConversationKind.Email, ChatSessionStatus.Open, now.AddHours(-5));
        var young = Session(ConversationKind.Assistant, ChatSessionStatus.Open, now.AddMinutes(-10));
        var closed = Session(ConversationKind.Assistant, ChatSessionStatus.Closed, now.AddHours(-5));
        var cleanup = Cleanup(now, new[] { empty, withMessages, support, direct, group, email, young, closed }, id => id == withMessages.Id ? 1 : 0);

        var count = await cleanup.CloseCurrentAsync(dryRun: true);

        count.ShouldBe(1);
        empty.Status.ShouldBe(ChatSessionStatus.Open);
    }

    [Fact]
    public async Task Close_uses_the_session_close_and_a_second_pass_closes_nothing()
    {
        var now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
        var empty = Session(ConversationKind.Assistant, ChatSessionStatus.Open, now.AddMinutes(-61));
        var sessions = Substitute.For<IChatSessionRepository>();
        sessions.GetListAsync(Arg.Any<Expression<Func<ChatSession, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new List<ChatSession> { empty });
        var cleanup = Cleanup(now, sessions, _ => 0);

        (await cleanup.CloseCurrentAsync(dryRun: false)).ShouldBe(1);
        empty.Status.ShouldBe(ChatSessionStatus.Closed);
        await sessions.Received(1).UpdateAsync(
            Arg.Is<ChatSession>(session => session.Id == empty.Id && session.Status == ChatSessionStatus.Closed),
            true,
            Arg.Any<CancellationToken>());

        (await cleanup.CloseCurrentAsync(dryRun: false)).ShouldBe(0);
        await sessions.Received(1).UpdateAsync(
            Arg.Any<ChatSession>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void A_missing_age_setting_defaults_to_sixty_minutes()
    {
        EmptyAssistantSessionCleanup.DefaultAgeMinutes.ShouldBe(60);
    }

    private static EmptyAssistantSessionCleanup Cleanup(DateTime now, IReadOnlyList<ChatSession> sessions, Func<Guid, long> messageCount)
    {
        var repository = Substitute.For<IChatSessionRepository>();
        repository.GetListAsync(Arg.Any<Expression<Func<ChatSession, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(sessions.ToList());
        return Cleanup(now, repository, messageCount);
    }

    private static EmptyAssistantSessionCleanup Cleanup(DateTime now, IChatSessionRepository sessions, Func<Guid, long> messageCount)
    {
        var messages = Substitute.For<IChatMessageRepository>();
        messages.GetCountBySessionAsync(Arg.Any<Guid>(), true, Arg.Any<CancellationToken>())
            .Returns(call => messageCount(call.Arg<Guid>()));
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(ChatSettingNames.General.EmptyAssistantSessionMinutes).Returns("60");
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(now);
        return new EmptyAssistantSessionCleanup(
            sessions,
            messages,
            new ChatSessionManager(sessions, Substitute.For<IChatParticipantRepository>()),
            settings,
            clock,
            NullLogger<EmptyAssistantSessionCleanup>.Instance);
    }

    private static ChatSession Session(ConversationKind kind, ChatSessionStatus status, DateTime created)
    {
        var session = new ChatSession(Guid.NewGuid(), null, "assistant", AccessMode.Internal, kind, ChannelOrigin.Admin);
        session.CreationTime = created;
        if (status == ChatSessionStatus.Closed)
        {
            session.Close();
        }

        return session;
    }
}
