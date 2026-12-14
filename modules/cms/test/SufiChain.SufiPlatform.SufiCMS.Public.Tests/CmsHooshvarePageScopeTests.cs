using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Data;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsHooshvarePageScopeTests
{
    [Fact]
    public async Task SiteBuilder_Restore_UsesSessionForCurrentPageOnly()
    {
        var pageA = Guid.NewGuid();
        var pageB = Guid.NewGuid();
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(new PagedResultDto<ChatSessionListDto>(2, new List<ChatSessionListDto>
            {
                Session(sessionB, pageB, new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc)),
                Session(sessionA, pageA, new DateTime(2026, 11, 27, 8, 0, 0, DateTimeKind.Utc))
            }));
        var messages = Substitute.For<IChatMessageAppService>();
        messages.GetListAsync(Arg.Is<GetChatMessageListInput>(input => input.SessionId == sessionA))
            .Returns(new PagedResultDto<ChatMessageDto>(1, new List<ChatMessageDto>
            {
                new() { Id = Guid.NewGuid(), SessionId = sessionA, Body = "Page A history" }
            }));
        messages.GetListAsync(Arg.Is<GetChatMessageListInput>(input => input.SessionId == sessionB))
            .Returns(new PagedResultDto<ChatMessageDto>(1, new List<ChatMessageDto>
            {
                new() { Id = Guid.NewGuid(), SessionId = sessionB, Body = "qa-pre113-cms36" }
            }));

        var conversation = Create(sessions, messages);
        conversation.BindPage(pageA);
        await conversation.InitializeAsync();

        conversation.SessionId.ShouldBe(sessionA);
        conversation.State.Messages.Select(message => message.Body).ShouldBe(new[] { "Page A history" });
    }

    [Fact]
    public async Task SiteBuilder_SwitchPage_DoesNotShowOtherPageHistoryOrUploadCard()
    {
        var pageA = Guid.NewGuid();
        var pageB = Guid.NewGuid();
        var sessionA = Guid.NewGuid();
        var uploadOnA = Guid.NewGuid();
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(new PagedResultDto<ChatSessionListDto>(1, new List<ChatSessionListDto>
            {
                Session(sessionA, pageA, DateTime.UtcNow)
            }));
        var messages = Substitute.For<IChatMessageAppService>();
        messages.GetListAsync(Arg.Any<GetChatMessageListInput>())
            .Returns(new PagedResultDto<ChatMessageDto>(1, new List<ChatMessageDto>
            {
                new() { Id = Guid.NewGuid(), SessionId = sessionA, Body = "Stay on A" }
            }));
        var pending = Substitute.For<ICmsPendingActionAppService>();
        pending.GetListAsync(Arg.Any<GetCmsPendingActionsInput>())
            .Returns(new List<CmsPendingActionDto>
            {
                new()
                {
                    Id = uploadOnA,
                    PageId = pageA,
                    Kind = CmsPendingActionKind.Upload,
                    Status = CmsPendingActionStatus.Pending
                }
            });
        var conversation = Create(sessions, messages, pending);
        conversation.BindPage(pageA);
        await conversation.InitializeAsync();
        (await conversation.RestorePendingActionsAsync(pageA, "upload")).ShouldBe(1);

        conversation.BindPage(pageB);

        conversation.IsInitialized.ShouldBeFalse();
        conversation.SessionId.ShouldBeNull();
        conversation.State.Messages.ShouldBeEmpty();
        conversation.PageId.ShouldBe(pageB);
        (await conversation.RestorePendingActionsAsync(pageB, "upload")).ShouldBe(0);
    }

    [Fact]
    public void SiteBuilder_PendingUploadCard_IsHiddenWhenPageIdDoesNotMatch()
    {
        var pageA = Guid.NewGuid();
        var pageB = Guid.NewGuid();
        CmsHooshvareConversation.ShowsOnEditorPage(pageA, pageB).ShouldBeFalse();
        CmsHooshvareConversation.ShowsOnEditorPage(pageA, pageA).ShouldBeTrue();
        CmsHooshvareConversation.ShowsOnEditorPage(null, pageB).ShouldBeTrue();
    }

    [Fact]
    public async Task SiteBuilder_NewPage_StartsEmptyConversation()
    {
        var page = Guid.NewGuid();
        var other = Guid.NewGuid();
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(new PagedResultDto<ChatSessionListDto>(1, new List<ChatSessionListDto>
            {
                Session(Guid.NewGuid(), other, DateTime.UtcNow)
            }));
        sessions.CreateAsync(Arg.Any<CreateChatSessionInput>())
            .Returns(call => new ChatSessionDto { Id = Guid.NewGuid() });
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "ok" });
        var pending = Substitute.For<ICmsPendingActionAppService>();
        pending.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());
        var conversation = Create(sessions, Substitute.For<IChatMessageAppService>(), pending, runtime);
        conversation.BindPage(page);

        await conversation.InitializeAsync();
        conversation.State.Messages.ShouldBeEmpty();
        conversation.SessionId.ShouldBeNull();

        await conversation.SendAsync(
            new SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerSendRequest { Body = "hello" },
            new Dictionary<string, string>(),
            "failed");

        await sessions.Received(1).CreateAsync(Arg.Is<CreateChatSessionInput>(input =>
            Convert.ToString(input.ExtraProperties[CmsHooshvareConversation.SessionPageIdKey]) == page.ToString("D")));
    }

    [Fact]
    public async Task Opening_the_editor_creates_no_session_and_the_first_send_creates_one()
    {
        var page = Guid.NewGuid();
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(new PagedResultDto<ChatSessionListDto>(0, new List<ChatSessionListDto>()));
        sessions.CreateAsync(Arg.Any<CreateChatSessionInput>())
            .Returns(call => new ChatSessionDto { Id = Guid.NewGuid() });
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "ok" });
        var pending = Substitute.For<ICmsPendingActionAppService>();
        pending.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());
        var conversation = CmsHooshvareConversationReplyTests.CreateConversation(
            runtime,
            pending,
            sessions,
            Substitute.For<IChatMessageAppService>(),
            new HooshvareCatalogItemDto
            {
                WorkspaceId = Guid.NewGuid(),
                AllowComposerContext = true,
                AllowComposerAudio = true,
                AllowComposerAttachment = true
            });
        conversation.BindPage(page);

        await conversation.InitializeAsync();

        conversation.SessionId.ShouldBeNull();
        await sessions.DidNotReceive().CreateAsync(Arg.Any<CreateChatSessionInput>());

        await conversation.SendAsync(
            new SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerSendRequest { Body = "hello" },
            new Dictionary<string, string>(),
            "failed");

        await sessions.Received(1).CreateAsync(Arg.Any<CreateChatSessionInput>());
    }

    [Fact]
    public void Assistant_title_uses_the_localized_name_and_the_entity_title()
    {
        var extra = new ExtraPropertyDictionary
        {
            [AssistantSessionProperties.HooshvareKey] = "SufiCMS:Writer",
            [AssistantSessionProperties.EntityType] = "CmsPage",
            [AssistantSessionProperties.EntityId] = Guid.NewGuid().ToString("D"),
            [AssistantSessionProperties.EntityTitle] = "About us"
        };

        AssistantSessionProperties.Format(extra, "SufiCMS:Writer", key =>
                key == "Hooshvare:SufiCMS:Writer:DisplayName" ? "نویسنده" : null)
            .ShouldBe("نویسنده · About us");

        AssistantSessionProperties.Format(new ExtraPropertyDictionary
        {
            [AssistantSessionProperties.HooshvareKey] = "SufiCMS:Writer"
        }, "SufiCMS:Writer", key => key == "Hooshvare:SufiCMS:Writer:DisplayName" ? "نویسنده" : null)
            .ShouldBe("نویسنده");
    }

    [Fact]
    public async Task A_closed_session_is_not_reused_and_the_next_send_creates_one()
    {
        var page = Guid.NewGuid();
        var closed = new ChatSessionListDto
        {
            Id = Guid.NewGuid(),
            Status = ChatSessionStatus.Closed,
            CreationTime = DateTime.UtcNow
        };
        closed.ExtraProperties[CmsHooshvareConversation.SessionPageIdKey] = page.ToString("D");
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(new PagedResultDto<ChatSessionListDto>(1, new List<ChatSessionListDto> { closed }));
        sessions.CreateAsync(Arg.Any<CreateChatSessionInput>())
            .Returns(new ChatSessionDto { Id = Guid.NewGuid() });
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "ok" });
        var pending = Substitute.For<ICmsPendingActionAppService>();
        pending.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());
        var conversation = CmsHooshvareConversationReplyTests.CreateConversation(
            runtime, pending, sessions, Substitute.For<IChatMessageAppService>());
        conversation.BindPage(page);

        await conversation.InitializeAsync();
        conversation.SessionId.ShouldBeNull();

        await conversation.SendAsync(
            new SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerSendRequest { Body = "again" },
            new Dictionary<string, string>(),
            "failed");

        await sessions.Received(1).CreateAsync(Arg.Any<CreateChatSessionInput>());
    }

    [Fact]
    public async Task Two_first_sends_for_the_same_page_create_one_session()
    {
        var page = Guid.NewGuid();
        var stored = new List<ChatSessionListDto>();
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(_ => new PagedResultDto<ChatSessionListDto>(stored.Count, stored.ToList()));
        sessions.CreateAsync(Arg.Any<CreateChatSessionInput>()).Returns(call =>
        {
            var created = new ChatSessionListDto
            {
                Id = Guid.NewGuid(),
                Status = ChatSessionStatus.Open
            };
            foreach (var pair in call.Arg<CreateChatSessionInput>().ExtraProperties)
            {
                created.ExtraProperties[pair.Key] = pair.Value;
            }
            stored.Add(created);
            return new ChatSessionDto { Id = created.Id };
        });
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "ok" });
        var pending = Substitute.For<ICmsPendingActionAppService>();
        pending.GetListAsync(Arg.Any<GetCmsPendingActionsInput>()).Returns(new List<CmsPendingActionDto>());

        CmsHooshvareConversation Open() => CmsHooshvareConversationReplyTests.CreateConversation(
            runtime, pending, sessions, Substitute.For<IChatMessageAppService>());

        var first = Open();
        var second = Open();
        first.BindPage(page);
        second.BindPage(page);
        await Task.WhenAll(
            first.SendAsync(new SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerSendRequest { Body = "one" }, new Dictionary<string, string>(), "failed"),
            second.SendAsync(new SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerSendRequest { Body = "two" }, new Dictionary<string, string>(), "failed"));

        await sessions.Received(1).CreateAsync(Arg.Any<CreateChatSessionInput>());
        first.SessionId.ShouldNotBeNull();
        second.SessionId.ShouldBe(first.SessionId);
    }

    private static ChatSessionListDto Session(Guid id, Guid pageId, DateTime activity)
    {
        var session = new ChatSessionListDto
        {
            Id = id,
            LastMessageTime = activity,
            CreationTime = activity
        };
        session.ExtraProperties[CmsHooshvareConversation.SessionPageIdKey] = pageId.ToString("D");
        return session;
    }

    private static CmsHooshvareConversation Create(
        IChatSessionAppService sessions,
        IChatMessageAppService messages,
        ICmsPendingActionAppService? pending = null,
        IHooshvareRuntimeAppService? runtime = null) =>
        CmsHooshvareConversationReplyTests.CreateConversation(
            runtime ?? Substitute.For<IHooshvareRuntimeAppService>(),
            pending,
            sessions,
            messages);
}
