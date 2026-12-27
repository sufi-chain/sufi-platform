using System.Globalization;
using System.Security.Claims;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// sufi-chain#386: the AI-first turn must post the Hooshvare reply into the Chat session so
/// the visitor widget and the operator console both read it from the transcript. The earlier
/// tests only proved the turn was queued (leaving the inbox) and that the opening prompt was
/// localized; none proved the reply actually reached the session. This closes that link.
/// </summary>
public class LiveChatAiFirstTurnTests
{
    [Fact]
    public async Task Ai_first_turn_posts_the_reply_into_the_session_the_visitor_reads()
    {
        var fixture = new Fixture();

        await fixture.Handler.ProcessHandoffToAiAsync(fixture.HandoffToAiEvent());

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());

        // Both sides read the same transcript: the widget and the operator console.
        var transcript = await fixture.ReadTranscriptAsync();
        transcript.Messages.Count.ShouldBe(1);
        transcript.Messages[0].Body.ShouldBe(Fixture.ReplyBody);
        transcript.Messages[0].SenderKind.ShouldBe(ChatMessageSenderKind.Assistant);
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
    }

    [Fact]
    public async Task Ai_first_turn_still_posts_the_reply_without_a_stamped_visitor_culture()
    {
        // Sessions started by an older widget, by the public API without Culture, or before the
        // culture stamp have no visitor culture. The opening turn must still greet the visitor
        // instead of failing and dropping the session back into the queue.
        var fixture = new Fixture(visitorCulture: null);

        await fixture.Handler.ProcessHandoffToAiAsync(fixture.HandoffToAiEvent());

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
    }

    [Fact]
    public async Task Visitor_message_gets_an_ai_reply_the_visitor_can_read()
    {
        var fixture = new Fixture();
        var visitorMessage = fixture.AddVisitorMessage("سلام، ساعت کاری پشتیبانی چیست؟");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());

        var transcript = await fixture.ReadTranscriptAsync();
        transcript.Messages.Select(message => message.SenderKind)
            .ShouldBe(new[] { ChatMessageSenderKind.Visitor, ChatMessageSenderKind.Assistant });
        transcript.Messages[1].Body.ShouldBe(Fixture.ReplyBody);
    }

    [Fact]
    public async Task HumanRequest_Fa_MovesSessionToWaiting_NoModelCall()
    {
        var fixture = new Fixture(visitorCulture: "fa", operatorOnline: true);
        var message = fixture.AddVisitorMessage("می‌خواهم با یک نفر صحبت کنم");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(message));

        await fixture.Runtime.DidNotReceive().SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
        await fixture.Handoff.Received(1).ReturnToWaitingAsync(
            fixture.Profile.Id,
            LiveChatHandoffReason.VisitorRequested,
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HumanRequest_En_MovesSessionToWaiting_NoModelCall()
    {
        var fixture = new Fixture(visitorCulture: "en", operatorOnline: true);
        var message = fixture.AddVisitorMessage("I want to talk to a person");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(message));

        await fixture.Runtime.DidNotReceive().SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
        await fixture.Handoff.Received(1).ReturnToWaitingAsync(
            fixture.Profile.Id,
            LiveChatHandoffReason.VisitorRequested,
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HumanRequest_PostsConnectingNoteInVisitorCulture()
    {
        var fixture = new Fixture(visitorCulture: "fa", operatorOnline: true);
        var message = fixture.AddVisitorMessage("اپراتور");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(message));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:ConnectingToAgent",
            Arg.Any<CancellationToken>());
        await fixture.Chat.DidNotReceive().SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HumanRequest_NoOperatorOnline_OneOfflineNote()
    {
        var fixture = new Fixture(visitorCulture: "en", operatorOnline: false);
        var first = fixture.AddVisitorMessage("operator");
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(first));
        var second = fixture.AddVisitorMessage("human");
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(second));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
        await fixture.Runtime.DidNotReceive().SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OrdinaryQuestion_StillGoesToModel()
    {
        var fixture = new Fixture(visitorCulture: "fa", operatorOnline: true);
        var message = fixture.AddVisitorMessage("ساعت کاری شما چیست؟");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(message));

        await fixture.Runtime.Received(1).SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
    }

    [Fact]
    public async Task AiReplyPromisingHandoff_WithoutRequest_LogsWarningOnly()
    {
        var fixture = new Fixture(visitorCulture: "en", operatorOnline: true);
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "Connecting you with an agent." });
        var message = fixture.AddVisitorMessage("What are your opening hours?");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(message));

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            "Connecting you with an agent.",
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
        fixture.Log.Warnings.ShouldContain(warning => warning.Contains("promised a human handoff", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_visitor_message_the_ai_cannot_answer_falls_back_to_the_queue_with_a_system_message()
    {
        var fixture = new Fixture();
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = string.Empty });
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(
            default,
            default!,
            default,
            default,
            default);
        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
        await fixture.Chat.DidNotReceive().SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:ConnectingToAgent",
            Arg.Any<CancellationToken>());
        await fixture.Handoff.Received(1).ReturnToWaitingAsync(
            fixture.Profile.Id,
            LiveChatHandoffReason.AiUnavailable,
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task An_online_operator_still_gets_the_connecting_message_when_ai_cannot_answer()
    {
        var fixture = new Fixture(operatorOnline: true);
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = string.Empty });
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:ConnectingToAgent",
            Arg.Any<CancellationToken>());
        await fixture.Chat.DidNotReceive().SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_offline_note_is_not_repeated_when_ai_fails_again()
    {
        var fixture = new Fixture();
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = string.Empty });

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("hello")));
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("still there?")));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_slow_model_still_posts_the_reply()
    {
        // 9.4 (sufi-chain#340): the removed deadline was 90s. A slow provider finishes and the reply is posted.
        var fixture = new Fixture();
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                await Task.Delay(TimeSpan.FromSeconds(2), call.Arg<CancellationToken>());
                return new HooshvareRuntimeResultDto { Message = Fixture.ReplyBody, UsedRag = true };
            });
        var visitorMessage = fixture.AddVisitorMessage("slow");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
    }

    [Fact]
    public async Task A_stored_turn_timeout_is_the_deadline_and_a_fast_reply_still_posts()
    {
        var fixture = new Fixture(storedTurnTimeoutSeconds: "90");
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.TurnTimeoutSetting!.Received().GetOrNullAsync(ChatSettingNames.Ai.TurnTimeoutSeconds);
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
    }

    [Fact]
    public async Task A_stored_one_second_turn_timeout_falls_back_instead_of_posting_a_late_reply()
    {
        var fixture = new Fixture(storedTurnTimeoutSeconds: "1", operatorOnline: true);
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30), call.Arg<CancellationToken>());
                return new HooshvareRuntimeResultDto { Message = "too late" };
            });
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceive().SendAiReplyAsync(
            fixture.ChatSessionId,
            "too late",
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:AiReplyFailed",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_slow_provider_that_keeps_retrying_stops_at_the_deadline_with_a_fallback()
    {
        var fixture = new Fixture(operatorOnline: true, turnDeadlineSeconds: 1);
        var attempts = 0;
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                attempts++;
                var token = call.Arg<CancellationToken>();
                for (var retry = 0; retry < 4; retry++)
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), token);
                }

                return new HooshvareRuntimeResultDto { Message = "too late" };
            });
        var visitorMessage = fixture.AddVisitorMessage("hello");
        var started = DateTime.UtcNow;

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        (DateTime.UtcNow - started).ShouldBeLessThan(TimeSpan.FromSeconds(5));
        attempts.ShouldBe(1);
        await fixture.Chat.DidNotReceive().SendAiReplyAsync(
            fixture.ChatSessionId,
            "too late",
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:AiReplyFailed",
            Arg.Any<CancellationToken>());
        await fixture.Handoff.Received(1).ReturnToWaitingAsync(
            fixture.Profile.Id,
            LiveChatHandoffReason.AiUnavailable,
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Shutdown_cancels_the_turn_without_a_fallback_handoff()
    {
        using var shutdown = new CancellationTokenSource();
        shutdown.Cancel();
        var fixture = new Fixture(applicationStopping: shutdown.Token);
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                call.Arg<CancellationToken>().ThrowIfCancellationRequested();
                return Task.FromResult(new HooshvareRuntimeResultDto { Message = Fixture.ReplyBody });
            });
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
        await fixture.Handoff.DidNotReceiveWithAnyArgs().ReturnToWaitingAsync(default, default, default, default);
    }

    [Fact]
    public async Task A_reply_is_dropped_when_the_session_closes_during_the_turn()
    {
        var fixture = new Fixture();
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                fixture.Profile.Close(DateTime.UtcNow);
                return Task.FromResult(new HooshvareRuntimeResultDto { Message = Fixture.ReplyBody, UsedRag = true });
            });
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
    }

    [Fact]
    public async Task A_reply_is_dropped_when_an_operator_takes_over_during_the_turn()
    {
        var fixture = new Fixture();
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                fixture.Profile.AssignToOperator(Guid.NewGuid(), LiveChatHandoffReason.OperatorTakeover, DateTime.UtcNow);
                return Task.FromResult(new HooshvareRuntimeResultDto { Message = Fixture.ReplyBody, UsedRag = true });
            });
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
    }

    [Fact]
    public async Task Claimed_operator_session_does_not_return_to_ai_while_the_claim_is_recent()
    {
        var fixture = new Fixture(initialMode: HandoffMode.Operator, operatorOnline: false);
        var visitorMessage = fixture.AddVisitorMessage("still talking to the operator");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Handoff.DidNotReceiveWithAnyArgs().TransferToAiAsync(default, default, default, default);
        await fixture.Runtime.DidNotReceive().SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_waiting_visitor_question_is_answered_by_the_visitor_hooshvare()
    {
        var fixture = new Fixture(initialMode: HandoffMode.Waiting);
        const string question = "چطور ابزارک گفت‌وگوی زنده را به همهٔ صفحه‌های سایتم اضافه کنم؟";
        var visitorMessage = fixture.AddVisitorMessage(question);

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Runtime.Received(1).SendAsync(
            Arg.Is<HooshvareRuntimeRequestDto>(request =>
                request.Message == question &&
                request.PersistChatSession == false &&
                request.MetadataJson != null &&
                request.MetadataJson.Contains(fixture.Profile.ProjectId.ToString("D"))),
            Arg.Any<CancellationToken>());
        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Ai);

        var transcript = await fixture.ReadTranscriptAsync();
        transcript.Messages.Select(message => message.SenderKind)
            .ShouldBe(new[] { ChatMessageSenderKind.Visitor, ChatMessageSenderKind.Assistant });
    }

    [Fact]
    public async Task A_waiting_visitor_gets_an_offline_note_when_the_hooshvare_cannot_answer()
    {
        var fixture = new Fixture(
            initialMode: HandoffMode.Waiting,
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"));
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(
            default,
            default!,
            default,
            default,
            default);
        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
        await fixture.Handoff.DidNotReceiveWithAnyArgs().TransferToAiAsync(default, default, default, default);
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Waiting);
    }

    [Fact]
    public async Task A_waiting_visitor_is_not_told_the_team_is_offline_when_an_operator_is_online()
    {
        var fixture = new Fixture(
            initialMode: HandoffMode.Waiting,
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"),
            operatorOnline: true);
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendSystemMessageAsync(default, default!, default);
        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Waiting);
    }

    [Fact]
    public async Task The_offline_note_is_posted_once_for_a_waiting_session()
    {
        var fixture = new Fixture(
            initialMode: HandoffMode.Waiting,
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"));
        var first = fixture.AddVisitorMessage("hello");
        var second = fixture.AddVisitorMessage("anyone there?");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(first));
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(second));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Waiting);
    }

    [Theory]
    [InlineData("fa")]
    [InlineData("en")]
    public async Task Waiting_AiUnavailable_NoOperatorOnline_TwoMessages_OneOfflineNoteInVisitorCulture(string culture)
    {
        var fixture = new Fixture(
            visitorCulture: culture,
            initialMode: HandoffMode.Waiting,
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"),
            operatorOnline: false,
            cultureAwareLocalizer: true);

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("first")));
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("second")));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            culture + ":LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
    }

    [Fact]
    public async Task Waiting_OperatorOnline_NoOfflineNote()
    {
        var fixture = new Fixture(
            visitorCulture: "fa",
            initialMode: HandoffMode.Waiting,
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"),
            operatorOnline: true,
            cultureAwareLocalizer: true);

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("سلام")));

        await fixture.Chat.DidNotReceive().SendSystemMessageAsync(
            fixture.ChatSessionId,
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FirstMessage_DuringStartWithAiTransition_IsAnsweredOnce()
    {
        var fixture = new Fixture(visitorCulture: "fa", initialMode: HandoffMode.Waiting);
        await fixture.Handler.ProcessVisitorMessageAsync(
            fixture.MessageSentEvent(fixture.AddVisitorMessage("ساعت کاری پشتیبانی چیست؟")));

        await fixture.Runtime.Received(1).SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
    }

    [Fact]
    public async Task FirstMessage_WritesOneUsageRow()
    {
        var fixture = new Fixture(visitorCulture: "fa", initialMode: HandoffMode.Waiting);
        await fixture.Handler.ProcessVisitorMessageAsync(
            fixture.MessageSentEvent(fixture.AddVisitorMessage("سلام")));

        await fixture.Runtime.Received(1).SendAsync(
            Arg.Any<HooshvareRuntimeRequestDto>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Waiting_AiOn_KbPhrase_GetsAiReply()
    {
        var fixture = new Fixture(visitorCulture: "fa", initialMode: HandoffMode.Waiting, operatorOnline: false);
        var question = fixture.AddVisitorMessage("ساعت کاری پشتیبانی چیست؟");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(question));

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Chat.DidNotReceive().SendSystemMessageAsync(
            fixture.ChatSessionId,
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task An_operator_owned_session_does_not_get_a_fallback_or_an_ai_reply_while_the_operator_is_online()
    {
        var fixture = new Fixture(initialMode: HandoffMode.Operator, operatorOnline: true);
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
        await fixture.Chat.DidNotReceiveWithAnyArgs().SendSystemMessageAsync(default, default!, default);
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Operator);
    }

    [Fact]
    public async Task An_operator_owned_session_gets_an_ai_reply_when_the_assigned_operator_is_offline()
    {
        var fixture = new Fixture(
            initialMode: HandoffMode.Operator,
            operatorOnline: false,
            operatorAssignedAt: DateTime.UtcNow.AddMinutes(-10));
        var visitorMessage = fixture.AddVisitorMessage("hello");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(visitorMessage));

        await fixture.Chat.Received(1).SendAiReplyAsync(
            fixture.ChatSessionId,
            Fixture.ReplyBody,
            fixture.WorkspaceId,
            Arg.Any<CancellationToken>(),
            Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>());
        await fixture.Handoff.Received(1).TransferToAiAsync(
            fixture.Profile.Id,
            fixture.WorkspaceId,
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Ai);
    }

    [Fact]
    public async Task An_operator_owned_session_gets_one_offline_note_when_ai_cannot_take_over()
    {
        var fixture = new Fixture(
            initialMode: HandoffMode.Operator,
            operatorOnline: false,
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"),
            operatorAssignedAt: DateTime.UtcNow.AddMinutes(-10));
        var first = fixture.AddVisitorMessage("hello");
        var second = fixture.AddVisitorMessage("still there?");

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(first));
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(second));

        await fixture.Chat.DidNotReceiveWithAnyArgs().SendAiReplyAsync(default, default!, default, default, default);
        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "LiveChat:OfflineNote",
            Arg.Any<CancellationToken>());
        fixture.Profile.HandoffMode.ShouldBe(HandoffMode.Operator);
    }

    [Fact]
    public async Task EnSession_PolicyDeny_RefusalInEnglish()
    {
        var fixture = new Fixture(
            visitorCulture: "en",
            policyResult: LiveChatAiPolicyResult.Deny("InboxAiDisabled"),
            operatorOnline: true,
            cultureAwareLocalizer: true);

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("hello")));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "en:LiveChat:AiPolicy:InboxAiDisabled",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnSession_AiReplyFailed_MessageInEnglish()
    {
        var fixture = new Fixture(visitorCulture: "en", operatorOnline: true, cultureAwareLocalizer: true);
        fixture.Runtime
            .When(runtime => runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>()))
            .Do(_ => fixture.CultureSeenByRuntime = CultureInfo.CurrentUICulture.Name);
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<Task<HooshvareRuntimeResultDto>>(_ => throw new InvalidOperationException("provider"));

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("hello")));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "en:LiveChat:AiReplyFailed",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FaSession_Fallback_MessageInPersian()
    {
        var fixture = new Fixture(visitorCulture: "fa", operatorOnline: true, cultureAwareLocalizer: true);
        fixture.Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns<Task<HooshvareRuntimeResultDto>>(_ => throw new InvalidOperationException("provider"));

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("سلام")));

        await fixture.Chat.Received(1).SendSystemMessageAsync(
            fixture.ChatSessionId,
            "fa:LiveChat:AiReplyFailed",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnSession_OpeningAndTurn_RunUnderEnCulture()
    {
        var fixture = new Fixture(visitorCulture: "en", cultureAwareLocalizer: true);

        await fixture.Handler.ProcessHandoffToAiAsync(fixture.HandoffToAiEvent());

        fixture.CultureSeenByRuntime.ShouldBe("en");
        fixture.LastMetadata.ShouldNotBeNull();
        fixture.LastMetadata.ShouldContain("visitorLanguage");
        fixture.LastMetadata.ShouldContain("\"en\"");

        fixture.CultureSeenByRuntime = null;
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("hello")));
        fixture.CultureSeenByRuntime.ShouldBe("en");
    }

    [Fact]
    public async Task NoStampedCulture_KeepsDefault()
    {
        var previous = CultureInfo.CurrentUICulture;
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fa");
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fa");
        try
        {
            var fixture = new Fixture(visitorCulture: null, cultureAwareLocalizer: true);
            await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("hello")));
            fixture.CultureSeenByRuntime.ShouldBe("fa");
            fixture.LastMetadata.ShouldNotBeNull();
            fixture.LastMetadata.ShouldNotContain("visitorLanguage");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public async Task Waiting_BindingNotReady_LogsInformationOnce()
    {
        var fixture = new Fixture(
            initialMode: HandoffMode.Waiting,
            policyResult: LiveChatAiPolicyResult.Allow(),
            bindingReady: false);

        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("one")));
        await fixture.Handler.ProcessVisitorMessageAsync(fixture.MessageSentEvent(fixture.AddVisitorMessage("two")));

        fixture.Log.Information.Count(line => line.Contains("visitor hooshvare is not ready", StringComparison.Ordinal))
            .ShouldBe(1);
    }

    private sealed class Fixture
    {
        public const string ReplyBody = "سلام! چطور می‌توانم کمک کنم؟";

        public Guid TenantId { get; } = Guid.NewGuid();
        public Guid ChatSessionId { get; } = Guid.NewGuid();
        public Guid WorkspaceId { get; } = Guid.NewGuid();
        public Guid AssignedOperatorId { get; }
        public LiveChatSessionProfile Profile { get; }
        public LiveChatAiReplyHandler Handler { get; }
        public ILiveChatChatIntegration Chat { get; } = Substitute.For<ILiveChatChatIntegration>();
        public IHooshvareRuntimeAppService Runtime { get; } = Substitute.For<IHooshvareRuntimeAppService>();
        public ILiveChatHandoffService Handoff { get; } = Substitute.For<ILiveChatHandoffService>();
        public CapturingLogger Log { get; } = new();
        public Volo.Abp.Settings.ISettingProvider? TurnTimeoutSetting { get; }
        public string? CultureSeenByRuntime { get; set; }
        public string? LastMetadata { get; private set; }

        private readonly List<ChatMessageDto> _messages = [];
        private readonly string? _visitorCulture;

        public Fixture(
            string? visitorCulture = "fa",
            CancellationToken applicationStopping = default,
            string? storedTurnTimeoutSeconds = null,
            HandoffMode initialMode = HandoffMode.Ai,
            LiveChatAiPolicyResult? policyResult = null,
            bool operatorOnline = false,
            int turnDeadlineSeconds = 0,
            bool cultureAwareLocalizer = false,
            bool bindingReady = true,
            DateTime? operatorAssignedAt = null)
        {
            _visitorCulture = visitorCulture;
            Profile = new LiveChatSessionProfile(
                Guid.NewGuid(),
                ChatSessionId,
                Guid.NewGuid(),
                Guid.NewGuid(),
                isAnonymous: true,
                visitorDisplayName: "Visitor",
                tenantId: TenantId,
                initialMode: initialMode == HandoffMode.Operator ? HandoffMode.Waiting : initialMode);
            AssignedOperatorId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
            if (initialMode == HandoffMode.Operator)
            {
                Profile.AssignToOperator(
                    AssignedOperatorId,
                    LiveChatHandoffReason.OperatorTakeover,
                    operatorAssignedAt ?? DateTime.UtcNow);
            }

            var sessions = Substitute.For<ILiveChatSessionProfileRepository>();
            sessions.FindByChatSessionIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.ArgAt<Guid>(0) == ChatSessionId ? Profile : null);
            sessions.FindAsync(Profile.Id).Returns(Profile);

            Chat.ExportTranscriptAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => new ChatTranscriptDto
                {
                    Session = BuildSession(),
                    Messages = _messages.ToList()
                });
            Chat.SendAiReplyAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<string>(),
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>(),
                    Arg.Any<Volo.Abp.Data.ExtraPropertyDictionary?>())
                .Returns(call =>
                {
                    var message = new ChatMessageDto
                    {
                        Id = Guid.NewGuid(),
                        SessionId = ChatSessionId,
                        Body = call.ArgAt<string>(1),
                        SenderKind = ChatMessageSenderKind.Assistant
                    };
                    _messages.Add(message);
                    return message;
                });
            Chat.SendSystemMessageAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var message = new ChatMessageDto
                    {
                        Id = Guid.NewGuid(),
                        SessionId = ChatSessionId,
                        Body = call.ArgAt<string>(1),
                        SenderKind = ChatMessageSenderKind.System
                    };
                    _messages.Add(message);
                    return message;
                });

            var inbox = new LiveChatInboxPolicy
            {
                InboxId = Profile.InboxId,
                ProjectId = Profile.ProjectId,
                AllowAnonymous = true,
                RequireContactBeforeChat = false,
                AiEnabled = true,
                DefaultAiHooshvareId = Guid.NewGuid(),
                InitialHandoffMode = LiveChatInitialHandoffMode.StartWithAi,
                AllowOperatorToAiHandoff = true,
                AllowAiToOperatorHandoff = true,
                AllowCreateTicket = false,
                AutoCreateTicketOnClose = false
            };
            var inboxes = Substitute.For<ILiveChatInboxResolver>();
            inboxes.FindByIdAsync(Profile.InboxId, Arg.Any<CancellationToken>()).Returns(inbox);
            inboxes.FindByEmbedTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(inbox);

            Handoff.TransferToAiAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(_ =>
                {
                    Profile.GiveToAi(WorkspaceId, LiveChatHandoffReason.GivenToAi, DateTime.UtcNow);
                    return Profile;
                });

            var policyGate = Substitute.For<ILiveChatAiPolicyGate>();
            policyGate.EvaluateAsync(Arg.Any<bool>(), Arg.Any<LiveChatInboxPolicy>(), Arg.Any<CancellationToken>())
                .Returns(policyResult ?? LiveChatAiPolicyResult.Allow());

            var bindingResolver = Substitute.For<ILiveChatInboxAiBindingResolver>();
            bindingResolver.ResolveAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns(new HelpDeskAiBindingResultDto
                {
                    ProjectId = Profile.ProjectId,
                    HooshvareId = inbox.DefaultAiHooshvareId,
                    WorkspaceId = WorkspaceId,
                    WorkspaceName = "support-workspace",
                    Source = HelpDeskAiBindingSource.Inbox,
                    Readiness = bindingReady
                        ? HelpDeskAiBindingReadiness.Ready
                        : HelpDeskAiBindingReadiness.MissingWorkspace
                });

            Runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var request = call.Arg<HooshvareRuntimeRequestDto>();
                    LastMetadata = request.MetadataJson;
                    CultureSeenByRuntime = CultureInfo.CurrentUICulture.Name;
                    return new HooshvareRuntimeResultDto
                    {
                        HooshvareId = inbox.DefaultAiHooshvareId ?? Guid.NewGuid(),
                        WorkspaceId = WorkspaceId,
                        WorkspaceName = "support-workspace",
                        Message = ReplyBody,
                        UsedRag = true
                    };
                });

            var mediaResolver = Substitute.For<ISufiAIMediaResolver>();
            mediaResolver.ResolveAsync(
                    Arg.Any<IEnumerable<Guid>>(),
                    Arg.Any<SufiAIMediaResolutionContext?>(),
                    Arg.Any<CancellationToken>())
                .Returns(Task.FromResult<IReadOnlyList<SufiAIMedia>>([]));

            var idempotency = Substitute.For<IDistributedEventIdempotencyStore>();
            idempotency.TryBeginAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<TimeSpan?>(),
                    Arg.Any<CancellationToken>(),
                    Arg.Any<string?>())
                .Returns(true);

            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentPrincipalAccessor>().Returns(new ThreadCurrentPrincipalAccessor());
            if (storedTurnTimeoutSeconds != null)
            {
                TurnTimeoutSetting = Substitute.For<Volo.Abp.Settings.ISettingProvider>();
                TurnTimeoutSetting.GetOrNullAsync(Arg.Any<string>()).Returns(storedTurnTimeoutSeconds);
                lazy.LazyGetService<Volo.Abp.Settings.ISettingProvider>().Returns(TurnTimeoutSetting);
            }
            else
            {
                lazy.LazyGetService<Volo.Abp.Settings.ISettingProvider>()
                    .Returns((Volo.Abp.Settings.ISettingProvider?)null);
            }

            if (applicationStopping.CanBeCanceled)
            {
                var lifetime = Substitute.For<IHostApplicationLifetime>();
                lifetime.ApplicationStopping.Returns(applicationStopping);
                lazy.LazyGetService<IHostApplicationLifetime>().Returns(lifetime);
            }

            var localizer = Substitute.For<IStringLocalizer<LiveChatResource>>();
            localizer[Arg.Any<string>()]
                .Returns(call =>
                {
                    var key = call.Arg<string>();
                    var value = cultureAwareLocalizer
                        ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName + ":" + key
                        : key;
                    return new LocalizedString(key, value);
                });

            var presence = Substitute.For<LiveChatPresenceService>(
                Substitute.For<IOperatorPresenceRepository>());
            presence.GetOnlineOperatorsAsync(
                    Arg.Any<IReadOnlyCollection<Guid>?>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    if (!operatorOnline)
                    {
                        return new List<Guid>();
                    }

                    var candidates = call.ArgAt<IReadOnlyCollection<Guid>?>(0);
                    if (candidates == null || candidates.Count == 0)
                    {
                        return new List<Guid> { AssignedOperatorId };
                    }

                    return candidates.Contains(AssignedOperatorId)
                        ? new List<Guid> { AssignedOperatorId }
                        : [];
                });

            Handler = new DeadlineHandler(
                sessions,
                Runtime,
                Chat,
                Handoff,
                policyGate,
                inboxes,
                bindingResolver,
                localizer,
                lazy,
                idempotency,
                mediaResolver,
                Substitute.For<ISufiAIAudioService>(),
                Log,
                Substitute.For<ILiveChatAiTurnQueue>(),
                presence,
                turnDeadlineSeconds);
        }

        private sealed class DeadlineHandler : LiveChatAiReplyHandler
        {
            private readonly int _turnDeadlineSeconds;

            public DeadlineHandler(
                ILiveChatSessionProfileRepository sessionRepository,
                IHooshvareRuntimeAppService hooshvareRuntime,
                ILiveChatChatIntegration chatIntegration,
                ILiveChatHandoffService handoffService,
                ILiveChatAiPolicyGate aiPolicyGate,
                ILiveChatInboxResolver inboxResolver,
                ILiveChatInboxAiBindingResolver aiBindingResolver,
                IStringLocalizer<LiveChatResource> localizer,
                IAbpLazyServiceProvider lazyServiceProvider,
                IDistributedEventIdempotencyStore idempotencyStore,
                ISufiAIMediaResolver mediaResolver,
                ISufiAIAudioService audioService,
                ILogger<LiveChatAiReplyHandler> logger,
                ILiveChatAiTurnQueue turnQueue,
                LiveChatPresenceService presenceService,
                int turnDeadlineSeconds)
                : base(
                    sessionRepository,
                    hooshvareRuntime,
                    chatIntegration,
                    handoffService,
                    aiPolicyGate,
                    inboxResolver,
                    aiBindingResolver,
                    localizer,
                    lazyServiceProvider,
                    idempotencyStore,
                    mediaResolver,
                    audioService,
                    logger,
                    turnQueue,
                    presenceService)
            {
                _turnDeadlineSeconds = turnDeadlineSeconds;
            }

            protected override int GetTurnDeadlineSeconds() =>
                _turnDeadlineSeconds > 0 ? _turnDeadlineSeconds : HooshvareTurnDeadline.DefaultSeconds;
        }

        public LiveChatHandoffChangedEto HandoffToAiEvent() => new()
        {
            Id = Guid.NewGuid(),
            SessionProfileId = Profile.Id,
            ChatSessionId = ChatSessionId,
            InboxId = Profile.InboxId,
            TenantId = TenantId,
            PreviousMode = HandoffMode.Waiting,
            CurrentMode = HandoffMode.Ai,
            Reason = LiveChatHandoffReason.GivenToAi,
            ChangedAt = DateTime.UtcNow
        };

        public ChatMessageDto AddVisitorMessage(string body)
        {
            var message = new ChatMessageDto
            {
                Id = Guid.NewGuid(),
                SessionId = ChatSessionId,
                TenantId = TenantId,
                Body = body,
                SenderKind = ChatMessageSenderKind.Visitor
            };
            _messages.Add(message);
            return message;
        }

        public ChatMessageSentEto MessageSentEvent(ChatMessageDto message) => new()
        {
            Id = Guid.NewGuid(),
            MessageId = message.Id,
            SessionId = ChatSessionId,
            TenantId = TenantId,
            SenderKind = ChatMessageSenderKind.Visitor,
            SentAt = DateTime.UtcNow
        };

        public Task<ChatTranscriptDto> ReadTranscriptAsync() =>
            Chat.ExportTranscriptAsync(ChatSessionId, includeInternal: false);

        public sealed class CapturingLogger : ILogger<LiveChatAiReplyHandler>
        {
            public List<string> Warnings { get; } = [];

            public List<string> Information { get; } = [];

            public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Warning)
                {
                    Warnings.Add(formatter(state, exception));
                }

                if (logLevel == LogLevel.Information)
                {
                    Information.Add(formatter(state, exception));
                }
            }

            private sealed class NullScope : IDisposable
            {
                public static readonly NullScope Instance = new();

                public void Dispose()
                {
                }
            }
        }

        private ChatSessionDto BuildSession()
        {
            var session = new ChatSessionDto { Id = ChatSessionId, TenantId = TenantId };
            // The visitor widget stamps its culture at session start; the AI turn reads it to
            // build a localized opening prompt.
            if (_visitorCulture != null)
            {
                session.ExtraProperties[LiveChatConsts.LiveChatVisitorCultureKey] = _visitorCulture;
            }

            return session;
        }
    }
}
