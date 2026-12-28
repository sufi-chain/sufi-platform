using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Application.Tests.Ai;

/// <summary>
/// sufi-chain#386: LiveChat AI turns leave the distributed-event inbox at once and run on a
/// per-session lane, so a 10 s model call no longer holds the inbox transaction.
/// </summary>
public class LiveChatAiTurnQueueTests
{
    [Fact]
    public async Task Visitor_message_is_queued_and_the_inbox_handler_returns_without_the_ai_turn()
    {
        var queue = Substitute.For<ILiveChatAiTurnQueue>();
        var repository = Substitute.For<ILiveChatSessionProfileRepository>();
        var handler = CreateHandler(queue, repository);
        var tenantId = Guid.NewGuid();
        var eto = new ChatMessageSentEto
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SessionId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            SenderKind = ChatMessageSenderKind.Visitor
        };

        var handled = handler.HandleEventAsync(eto);

        handled.IsCompletedSuccessfully.ShouldBeTrue();
        await handled;
        queue.Received(1).Enqueue(
            eto.SessionId,
            tenantId,
            Arg.Is<ChatMessageSentEto>(copy => copy != eto && copy.MessageId == eto.MessageId && copy.Id == eto.Id),
            Arg.Any<Func<LiveChatAiReplyHandler, ChatMessageSentEto, Task>>());
        // Nothing of the turn (profile load, idempotency claim, model call) ran in the inbox.
        await repository.DidNotReceiveWithAnyArgs().FindByChatSessionIdAsync(default, default, default);
    }

    [Theory]
    [InlineData(ChatMessageSenderKind.Operator)]
    [InlineData(ChatMessageSenderKind.Assistant)]
    [InlineData(ChatMessageSenderKind.System)]
    public async Task Non_visitor_messages_are_not_queued(ChatMessageSenderKind senderKind)
    {
        var queue = Substitute.For<ILiveChatAiTurnQueue>();
        var handler = CreateHandler(queue, Substitute.For<ILiveChatSessionProfileRepository>());

        await handler.HandleEventAsync(new ChatMessageSentEto
        {
            SessionId = Guid.NewGuid(),
            SenderKind = senderKind
        });

        queue.DidNotReceiveWithAnyArgs().Enqueue<ChatMessageSentEto>(default, default, default!, default!);
    }

    [Fact]
    public async Task Handoff_to_ai_queues_the_opening_turn_and_other_modes_do_not()
    {
        var queue = Substitute.For<ILiveChatAiTurnQueue>();
        var handler = CreateHandler(queue, Substitute.For<ILiveChatSessionProfileRepository>());
        var chatSessionId = Guid.NewGuid();

        await handler.HandleEventAsync(new LiveChatHandoffChangedEto
        {
            ChatSessionId = chatSessionId,
            CurrentMode = HandoffMode.Operator
        });
        queue.DidNotReceiveWithAnyArgs().Enqueue<LiveChatHandoffChangedEto>(default, default, default!, default!);

        await handler.HandleEventAsync(new LiveChatHandoffChangedEto
        {
            ChatSessionId = chatSessionId,
            CurrentMode = HandoffMode.Ai
        });
        queue.Received(1).Enqueue(
            chatSessionId,
            Arg.Any<Guid?>(),
            Arg.Any<LiveChatHandoffChangedEto>(),
            Arg.Any<Func<LiveChatAiReplyHandler, LiveChatHandoffChangedEto, Task>>());
    }

    [Fact]
    public async Task Lane_runs_one_session_in_order_with_the_event_tenant_in_its_own_unit_of_work()
    {
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWorkManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(unitOfWork);
        var currentTenant = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(currentTenant);
        services.AddSingleton(unitOfWorkManager);
        services.AddTransient(_ => CreateHandler(
            Substitute.For<ILiveChatAiTurnQueue>(),
            Substitute.For<ILiveChatSessionProfileRepository>()));
        await using var provider = services.BuildServiceProvider();
        var queue = new LiveChatAiTurnQueue(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<LiveChatAiTurnQueue>.Instance);

        var sessionId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var seen = new ConcurrentQueue<(int Order, Guid? Tenant)>();
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        queue.Enqueue(sessionId, tenantId, new ChatMessageSentEto(), async (_, _) =>
        {
            seen.Enqueue((1, currentTenant.Id));
            firstStarted.TrySetResult();
            await releaseFirst.Task;
        });
        queue.Enqueue(sessionId, tenantId, new ChatMessageSentEto(), (_, _) =>
        {
            seen.Enqueue((2, currentTenant.Id));
            done.TrySetResult();
            return Task.CompletedTask;
        });

        // Enqueue returned while the first turn is still running.
        await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        seen.Count.ShouldBe(1);
        currentTenant.Id.ShouldBeNull();

        releaseFirst.TrySetResult();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));

        seen.Select(item => item.Order).ShouldBe(new[] { 1, 2 });
        seen.ShouldAllBe(item => item.Tenant == tenantId);
        unitOfWorkManager.Received(2).Begin(
            Arg.Is<AbpUnitOfWorkOptions>(options => options.IsTransactional == false),
            true);
        await unitOfWork.Received(2).CompleteAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_failed_turn_does_not_stop_the_next_one()
    {
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(Substitute.For<IUnitOfWork>());
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance));
        services.AddSingleton(unitOfWorkManager);
        services.AddTransient(_ => CreateHandler(
            Substitute.For<ILiveChatAiTurnQueue>(),
            Substitute.For<ILiveChatSessionProfileRepository>()));
        await using var provider = services.BuildServiceProvider();
        var queue = new LiveChatAiTurnQueue(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<LiveChatAiTurnQueue>.Instance);
        var sessionId = Guid.NewGuid();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        queue.Enqueue<ChatMessageSentEto>(sessionId, null, new ChatMessageSentEto(),
            (_, _) => throw new InvalidOperationException("model timeout"));
        queue.Enqueue<ChatMessageSentEto>(sessionId, null, new ChatMessageSentEto(), (_, _) =>
        {
            done.TrySetResult();
            return Task.CompletedTask;
        });

        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static LiveChatAiReplyHandler CreateHandler(
        ILiveChatAiTurnQueue queue,
        ILiveChatSessionProfileRepository repository)
    {
        var ctor = typeof(LiveChatAiReplyHandler).GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .First();
        var args = ctor.GetParameters().Select(p =>
            p.ParameterType == typeof(ILiveChatAiTurnQueue) ? queue
            : p.ParameterType == typeof(ILiveChatSessionProfileRepository) ? repository
            : p.ParameterType == typeof(IAbpLazyServiceProvider) ? Substitute.For<IAbpLazyServiceProvider>()
            : p.ParameterType.IsInterface ? Substitute.For(new[] { p.ParameterType }, Array.Empty<object>())
            : p.HasDefaultValue ? p.DefaultValue
            : null).ToArray();
        return (LiveChatAiReplyHandler)ctor.Invoke(args);
    }
}
