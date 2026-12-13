using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class AssistantReplyWatchdogSavedTranscriptTests
{
    [Fact]
    public async Task Watchdog_DoesNotWarnWhenAssistantTranscriptWasSaved()
    {
        var sessionId = Guid.NewGuid();
        var userMessageId = Guid.NewGuid();
        var sentAt = new DateTime(2026, 11, 27, 16, 59, 0, DateTimeKind.Utc);
        var stored = new ChatMessage(
            Guid.NewGuid(),
            null,
            sessionId,
            "model reply",
            ChatMessageSenderKind.Assistant);
        stored.CreationTime = sentAt.AddSeconds(10);

        var messages = Substitute.For<IChatMessageRepository>();
        messages.GetListBySessionAsync(sessionId, false, 0, 50, Arg.Any<CancellationToken>())
            .Returns(new List<ChatMessage> { stored });
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager.Begin(requiresNew: true, isTransactional: false).Returns(unitOfWork);

        var watchdog = new ChatAssistantReplyWatchdog(
            Substitute.For<IServiceScopeFactory>(),
            Substitute.For<IServiceProvider>(),
            Substitute.For<ISettingProvider>(),
            messages,
            Substitute.For<ICurrentTenant>(),
            unitOfWorkManager,
            Substitute.For<ILogger<ChatAssistantReplyWatchdog>>());

        var unanswered = await watchdog.LogIfUnansweredAsync(null, sessionId, userMessageId, sentAt, 45);
        unanswered.ShouldBeFalse();
    }
}
