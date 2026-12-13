using System.ComponentModel.DataAnnotations;
using System.IO;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EventBus.Distributed;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Integration;

/// <summary>
/// sufi-chain#551: a 40000-character assistant reply is stored as ordered body-sized parts.
/// User, visitor, and operator inputs stay limited to <see cref="ChatConsts.MaxMessageBodyLength"/>.
/// </summary>
public class LongAssistantReplyTests
{
    [Fact]
    public async Task A_40k_bot_reply_is_delegated_once_with_its_marker()
    {
        var sessionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var reply = new string('a', 40_000);
        var marker = new ExtraPropertyDictionary { ["helpdesk.kb.proposal"] = "draft" };
        var sent = new List<SendAssistantTranscriptInput>();
        var firstId = Guid.NewGuid();
        var writer = Substitute.For<IChatAssistantTranscriptWriter>();
        writer.SaveForCurrentUserAsync(Arg.Any<SendAssistantTranscriptInput>())
            .Returns(call =>
            {
                var input = call.Arg<SendAssistantTranscriptInput>();
                sent.Add(input);
                return new List<ChatMessageDto>
                {
                    new()
                    {
                        Id = firstId,
                        SessionId = input.SessionId,
                        Body = input.Body,
                        SenderKind = ChatMessageSenderKind.Assistant
                    }
                };
            });

        var service = new ChatIntegrationService(
            Substitute.For<IChatSessionAppService>(),
            Substitute.For<IChatMessageAppService>(),
            Substitute.For<IChatSessionRepository>(),
            Substitute.For<IChatMessageRepository>(),
            Substitute.For<IChatParticipantRepository>(),
            new ChatSessionManager(
                Substitute.For<IChatSessionRepository>(),
                Substitute.For<IChatParticipantRepository>()),
            new ChatMessageManager(
                Substitute.For<IChatMessageRepository>(),
                Substitute.For<IChatParticipantRepository>(),
                Substitute.For<IChatSessionRepository>()),
            Substitute.For<IChatSessionDtoEnricher>(),
            new ChatApplicationMapper(),
            new NullChatRealtimeNotifier(),
            Substitute.For<IDistributedEventBus>(),
            writer);

        var returnedId = await service.PostBotMessageAsync(new PostBotMessageInput
        {
            SessionId = sessionId,
            Body = reply,
            ExtraProperties = marker
        });

        sent.Count.ShouldBe(1);
        sent[0].SessionId.ShouldBe(sessionId);
        sent[0].Body.ShouldBe(reply);
        sent[0].ExtraProperties["helpdesk.kb.proposal"].ShouldBe("draft");
        returnedId.ShouldBe(firstId);
    }

    [Fact]
    public async Task A_short_bot_reply_stays_one_message()
    {
        var sent = new List<string>();
        var writer = Substitute.For<IChatAssistantTranscriptWriter>();
        writer.SaveForCurrentUserAsync(Arg.Any<SendAssistantTranscriptInput>())
            .Returns(call =>
            {
                var input = call.Arg<SendAssistantTranscriptInput>();
                sent.Add(input.Body);
                return new List<ChatMessageDto>
                {
                    new() { Id = Guid.NewGuid(), Body = input.Body, SessionId = input.SessionId }
                };
            });

        var service = new ChatIntegrationService(
            Substitute.For<IChatSessionAppService>(),
            Substitute.For<IChatMessageAppService>(),
            Substitute.For<IChatSessionRepository>(),
            Substitute.For<IChatMessageRepository>(),
            Substitute.For<IChatParticipantRepository>(),
            new ChatSessionManager(
                Substitute.For<IChatSessionRepository>(),
                Substitute.For<IChatParticipantRepository>()),
            new ChatMessageManager(
                Substitute.For<IChatMessageRepository>(),
                Substitute.For<IChatParticipantRepository>(),
                Substitute.For<IChatSessionRepository>()),
            Substitute.For<IChatSessionDtoEnricher>(),
            new ChatApplicationMapper(),
            new NullChatRealtimeNotifier(),
            Substitute.For<IDistributedEventBus>(),
            writer);

        await service.PostBotMessageAsync(new PostBotMessageInput
        {
            SessionId = Guid.NewGuid(),
            Body = "offline-reply"
        });

        sent.ShouldBe(new[] { "offline-reply" });
    }

    [Fact]
    public void Assistant_transcript_is_not_a_messages_send_http_endpoint()
    {
        var controller = ReadSource(
            Path.Combine("src", "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "Controllers", "ChatMessageController.cs"));
        var contract = ReadSource(
            Path.Combine("src", "SufiChain.SufiPlatform.SufiCom.Chat.Application.Contracts", "Messages", "IChatMessageAppService.cs"));

        controller.ShouldNotContain("assistant-transcript");
        controller.ShouldNotContain("SendAssistantTranscriptAsync");
        contract.ShouldNotContain("SendAssistantTranscriptAsync");
    }

    [Fact]
    public void User_inputs_stay_limited_to_16000_characters()
    {
        var over = new string('u', ChatConsts.MaxMessageBodyLength + 1);
        var atLimit = new string('u', ChatConsts.MaxMessageBodyLength);

        Accepts(new SendChatMessageInput { SessionId = Guid.NewGuid(), Body = atLimit }).ShouldBeTrue();
        Accepts(new SendChatMessageInput { SessionId = Guid.NewGuid(), Body = over }).ShouldBeFalse();
        Accepts(new PostVisitorMessageInput { SessionId = Guid.NewGuid(), Body = over }).ShouldBeFalse();
        Accepts(new PostOperatorMessageInput { SessionId = Guid.NewGuid(), Body = over }).ShouldBeFalse();
        Accepts(new PostOwnedMessageInput { SessionId = Guid.NewGuid(), Body = over }).ShouldBeFalse();
        Accepts(new PostBotMessageInput { SessionId = Guid.NewGuid(), Body = new string('a', 40_000) }).ShouldBeTrue();
    }

    private static string ReadSource(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "modules", "suficom", "chat", relativePath);
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }

    private static bool Accepts(object input)
    {
        var results = new List<ValidationResult>();
        return Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
    }
}
