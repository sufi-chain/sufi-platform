using NSubstitute;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class InternalNoteNotificationTests
{
    [Fact]
    public async Task An_internal_note_is_not_sent_to_the_requester()
    {
        var requesterId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var dispatcher = Substitute.For<INotificationDispatcher>();
        var orchestrator = CreateOrchestrator(dispatcher);

        await orchestrator.OnCommentAddedAsync(
            Context(requesterId, assigneeId),
            Guid.NewGuid(),
            isInternalNote: true);

        await dispatcher.Received(1).DispatchAsync(
            Arg.Is<TicketNotificationContext>(notification =>
                notification.EventName == nameof(TicketEventType.NoteAdded) &&
                notification.RequesterUserId == null &&
                notification.AssigneeId == assigneeId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_public_reply_is_still_sent_to_the_requester()
    {
        var requesterId = Guid.NewGuid();
        var dispatcher = Substitute.For<INotificationDispatcher>();
        var orchestrator = CreateOrchestrator(dispatcher);

        await orchestrator.OnCommentAddedAsync(
            Context(requesterId, assigneeId: null),
            Guid.NewGuid(),
            isInternalNote: false);

        await dispatcher.Received(1).DispatchAsync(
            Arg.Is<TicketNotificationContext>(notification =>
                notification.EventName == nameof(TicketEventType.Replied) &&
                notification.RequesterUserId == requesterId),
            Arg.Any<CancellationToken>());
    }

    private static DefaultTicketAutomationOrchestrator CreateOrchestrator(INotificationDispatcher dispatcher)
    {
        return new DefaultTicketAutomationOrchestrator(
            Substitute.For<ITicketRepository>(),
            new TicketManager(Substitute.For<ITicketNumberGenerator>()),
            Substitute.For<IPriorityEngine>(),
            Substitute.For<ITicketRoutingService>(),
            Substitute.For<IAssignmentService>(),
            Substitute.For<ISlaComputationService>(),
            Substitute.For<IEscalationEngine>(),
            dispatcher,
            Substitute.For<IUnitOfWorkManager>(),
            Substitute.For<IDistributedEventBus>());
    }

    private static TicketAutomationContext Context(Guid requesterId, Guid? assigneeId)
    {
        return new TicketAutomationContext
        {
            TicketId = Guid.NewGuid(),
            TicketNumber = "HD-17",
            RequesterUserId = requesterId,
            AssignedAgentId = assigneeId
        };
    }
}
