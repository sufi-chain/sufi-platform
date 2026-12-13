using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsHooshvareHistoryReloadTests
{
    [Fact]
    public async Task Initialize_reloads_the_persisted_transcript_after_a_remount()
    {
        var sessionId = Guid.NewGuid();
        var assistantId = Guid.NewGuid();
        var sessions = Substitute.For<IChatSessionAppService>();
        sessions.GetMySessionsAsync(Arg.Any<GetMyChatSessionsInput>())
            .Returns(new PagedResultDto<ChatSessionListDto>(1, new List<ChatSessionListDto>
            {
                new()
                {
                    Id = sessionId,
                    AssistantId = assistantId,
                    LastMessageTime = new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc),
                    CreationTime = new DateTime(2026, 11, 23, 7, 0, 0, DateTimeKind.Utc)
                }
            }));
        var messages = Substitute.For<IChatMessageAppService>();
        messages.GetListAsync(Arg.Any<GetChatMessageListInput>())
            .Returns(new PagedResultDto<ChatMessageDto>(1, new List<ChatMessageDto>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    SessionId = sessionId,
                    Body = "Earlier turn",
                    CreationTime = new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc)
                }
            }));

        var first = CmsHooshvareConversationReplyTests.CreateConversation(
            Substitute.For<SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.IHooshvareRuntimeAppService>(),
            sessions: sessions,
            messages: messages);
        await first.InitializeAsync();

        first.SessionId.ShouldBe(sessionId);
        first.State.Messages.Count.ShouldBe(1);
        first.State.Messages[0].Body.ShouldBe("Earlier turn");

        var remounted = CmsHooshvareConversationReplyTests.CreateConversation(
            Substitute.For<SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.IHooshvareRuntimeAppService>(),
            sessions: sessions,
            messages: messages);
        await remounted.InitializeAsync();

        remounted.State.Messages.ShouldNotBeEmpty();
        remounted.State.Messages[0].Body.ShouldBe("Earlier turn");
        CmsHooshvareAssistantChoice.Choose(isPost: false, writerActivity: first.State.Messages[0].CreationTime, siteBuilderActivity: null)
            .ShouldBe(SufiCMSHooshvareKeys.Writer);
    }
}
