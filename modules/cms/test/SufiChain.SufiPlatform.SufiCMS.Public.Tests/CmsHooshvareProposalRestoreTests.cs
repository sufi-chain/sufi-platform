using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>
/// sufi-chain#340: a proposal was stored under a random conversation id, not the chat session, and after a reload the
/// page showed no way to accept or reject it.
/// </summary>
public class CmsHooshvareProposalRestoreTests
{
    private readonly IHooshvareRuntimeAppService _runtime = Substitute.For<IHooshvareRuntimeAppService>();
    private readonly ICmsPendingActionAppService _pendingActions = Substitute.For<ICmsPendingActionAppService>();
    private readonly IChatSessionAppService _sessions = Substitute.For<IChatSessionAppService>();

    private CmsHooshvareConversation Create() =>
        CmsHooshvareConversationReplyTests.CreateConversation(_runtime, _pendingActions, _sessions);

    [Fact]
    public async Task Proposals_of_a_turn_are_stored_and_looked_up_under_the_chat_session_id()
    {
        var sessionId = Guid.NewGuid();
        _sessions.CreateAsync(Arg.Any<CreateChatSessionInput>()).Returns(new ChatSessionDto { Id = sessionId });
        Guid? turnConversationId = null;
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            turnConversationId = CmsHooshvareTurnScope.Current?.ConversationId;
            return new HooshvareRuntimeResultDto { Message = "done", SessionId = sessionId };
        });
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());
        var conversation = Create();

        (await conversation.SendAsync(new ChatComposerSendRequest { Body = "hi" }, new Dictionary<string, string>(), "failed")).ShouldBeTrue();

        turnConversationId.ShouldBe(sessionId);
        conversation.ConversationId.ShouldBe(sessionId);
        await _runtime.Received(1).SendAsync(Arg.Is<HooshvareRuntimeRequestDto>(r => r.SessionId == sessionId), Arg.Any<CancellationToken>());
        await _pendingActions.Received(1).GetListAsync(Arg.Is<GetCmsPendingActionsInput>(input => input.HooshvareSessionId == sessionId));
    }

    [Fact]
    public async Task Cards_of_the_turn_are_attached_even_if_the_runtime_answers_with_another_session()
    {
        var sessionId = Guid.NewGuid();
        var action = new CmsPendingActionDto { Id = Guid.NewGuid(), Status = CmsPendingActionStatus.Pending, HooshvareSessionId = sessionId };
        _sessions.CreateAsync(Arg.Any<CreateChatSessionInput>()).Returns(new ChatSessionDto { Id = sessionId });
        _runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "done", SessionId = Guid.NewGuid() });
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());
        _pendingActions.GetListAsync(Arg.Is<GetCmsPendingActionsInput>(input => input.HooshvareSessionId == sessionId))
            .Returns(new List<CmsPendingActionDto> { action });
        var conversation = Create();

        await conversation.SendAsync(new ChatComposerSendRequest { Body = "hi" }, new Dictionary<string, string>(), "failed");

        conversation.LatestReplyHasActions.ShouldBeTrue();
        conversation.GetActionIds(conversation.State.Messages.Last()).ShouldBe(new[] { action.Id });
    }

    [Fact]
    public void Without_a_chat_session_the_fallback_id_is_renewed_by_reset()
    {
        var conversation = Create();
        var first = conversation.ConversationId;

        conversation.Reset();

        conversation.SessionId.ShouldBeNull();
        conversation.ConversationId.ShouldNotBe(first);
    }

    [Fact]
    public async Task Reopened_editor_shows_only_open_proposals_for_this_page_once()
    {
        var pageId = Guid.NewGuid();
        var open = new CmsPendingActionDto { Id = Guid.NewGuid(), PageId = pageId, Status = CmsPendingActionStatus.Pending };
        var otherPage = new CmsPendingActionDto { Id = Guid.NewGuid(), PageId = Guid.NewGuid(), Status = CmsPendingActionStatus.Pending };
        var confirmed = new CmsPendingActionDto { Id = Guid.NewGuid(), PageId = pageId, Status = CmsPendingActionStatus.Confirmed };
        _pendingActions.GetListAsync(Arg.Is<GetCmsPendingActionsInput>(input =>
                input.PageId == pageId && input.Status == CmsPendingActionStatus.Pending && input.HooshvareSessionId == null))
            .Returns(new List<CmsPendingActionDto> { open, otherPage, confirmed });
        var conversation = Create();
        var raised = 0;
        conversation.ReplyReceived += () => raised++;

        (await conversation.RestorePendingActionsAsync(pageId, "restored")).ShouldBe(1);

        conversation.LatestReply.ShouldBe("restored");
        conversation.LatestReplyHasActions.ShouldBeTrue();
        raised.ShouldBe(1);
        conversation.GetActionIds(conversation.State.Messages.Last()).ShouldBe(new[] { open.Id });

        var messages = conversation.State.Messages.Count();
        (await conversation.RestorePendingActionsAsync(pageId, "restored")).ShouldBe(0);
        conversation.State.Messages.Count().ShouldBe(messages);
    }

    [Fact]
    public async Task Discard_ClearsPreviewAndPendingBanner_WithoutRemount()
    {
        var pageId = Guid.NewGuid();
        var open = new CmsPendingActionDto { Id = Guid.NewGuid(), PageId = pageId, Status = CmsPendingActionStatus.Pending };
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>())
            .Returns(new List<CmsPendingActionDto> { open });
        var conversation = Create();
        var messageCount = 0;
        (await conversation.RestorePendingActionsAsync(pageId, "Suggestions from an earlier conversation on this page are still waiting for you.")).ShouldBe(1);
        messageCount = conversation.State.Messages.Count();
        conversation.LatestReply.ShouldNotBeNull();

        var review = new CmsStyleReviewSession();
        review.Discarded += conversation.ClearDiscardedProposal;
        review.Present(new CmsStyleReview
        {
            ActionId = open.Id,
            IsPendingAction = true,
            Proposed = new CmsStyleReviewSide { Html = "<p>پیشنهاد بخش</p>" }
        });
        review.Current.ShouldNotBeNull();

        await review.DiscardCurrentAsync(_ => Task.CompletedTask);

        review.Current.ShouldBeNull();
        conversation.LatestReply.ShouldBeNull();
        conversation.LatestReplyHasActions.ShouldBeFalse();
        conversation.GetActionIds(conversation.State.Messages.Last()).ShouldBeEmpty();
        conversation.State.Messages.Count().ShouldBe(messageCount);
    }

    [Fact]
    public async Task Nothing_open_adds_no_message()
    {
        _pendingActions.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());
        var conversation = Create();

        (await conversation.RestorePendingActionsAsync(Guid.NewGuid(), "restored")).ShouldBe(0);

        conversation.LatestReply.ShouldBeNull();
        conversation.State.Messages.Count().ShouldBe(0);
    }
}
