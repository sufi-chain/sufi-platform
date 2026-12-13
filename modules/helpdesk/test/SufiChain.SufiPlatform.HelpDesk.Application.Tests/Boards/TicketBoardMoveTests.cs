using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardMoveTests
{
    [Fact]
    public void A_new_column_warns_at_the_limit_and_can_block()
    {
        TicketBoardWip.Evaluate(limit: null, TicketBoardWipMode.Block, occupancy: 5, enteringColumn: true)
            .ShouldBe(TicketBoardWipDecision.Allow);
        TicketBoardWip.Evaluate(2, TicketBoardWipMode.Block, occupancy: 1, enteringColumn: true)
            .ShouldBe(TicketBoardWipDecision.Allow);
        TicketBoardWip.Evaluate(2, TicketBoardWipMode.Warn, occupancy: 2, enteringColumn: false)
            .ShouldBe(TicketBoardWipDecision.Allow);
        TicketBoardWip.Evaluate(2, TicketBoardWipMode.Warn, occupancy: 2, enteringColumn: true)
            .ShouldBe(TicketBoardWipDecision.Warn);
        TicketBoardWip.Evaluate(2, TicketBoardWipMode.Block, occupancy: 2, enteringColumn: true)
            .ShouldBe(TicketBoardWipDecision.Block);
        TicketBoardWip.Evaluate(2, (TicketBoardWipMode)0, occupancy: 9, enteringColumn: true)
            .ShouldBe(TicketBoardWipDecision.Warn);

        var board = new TicketBoard(Guid.NewGuid(), null, Guid.NewGuid(), "Service", true);
        board.AddColumn(Guid.NewGuid(), Guid.NewGuid(), 0, 3).WipMode.ShouldBe(TicketBoardWipMode.Warn);
    }

    [Fact]
    public void Ranks_append_and_prepend_without_renumbering_the_column()
    {
        var first = BoardRank.First();
        var end = BoardRank.Append(first);
        var start = BoardRank.Prepend(first);
        string.CompareOrdinal(start, first).ShouldBeLessThan(0);
        string.CompareOrdinal(first, end).ShouldBeLessThan(0);
        BoardRank.Append(null).ShouldBe(first);
        BoardRank.Pick(["b", "a", "c"], descending: true, beforeRank: "c").ShouldBe("b");
        BoardRank.Pick(["b", "a"], descending: false, beforeRank: null).ShouldBe("a");
    }

    [Fact]
    public async Task Create_places_the_ticket_after_the_last_rank()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = new Ticket(
            Guid.NewGuid(),
            "HD-1",
            "One",
            "Body",
            TicketPriority.Normal,
            null,
            null,
            null,
            workflow,
            Guid.NewGuid());
        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindLastBoardRankAsync(ticket.ProjectId, ticket.WorkflowStatusId, ticket.Id, Arg.Any<CancellationToken>())
            .Returns("V");

        await new TicketBoardRankAssigner(tickets).AssignInitialAsync(ticket);

        ticket.BoardRank.ShouldBe(BoardRank.Append("V"));
    }

    [Fact]
    public async Task Reorder_persists_rank_and_publishes_the_move()
    {
        var harness = Harness(wipMode: TicketBoardWipMode.Warn, limit: 1, occupancy: 1);
        harness.Tickets.FindLastBoardRankAsync(harness.ProjectId, harness.StatusId, harness.Ticket.Id, Arg.Any<CancellationToken>())
            .Returns("U");

        var result = await harness.Service.MoveAsync(new MoveTicketOnBoardInput
        {
            BoardId = harness.BoardId,
            TicketId = harness.Ticket.Id,
            ToWorkflowStatusId = harness.StatusId,
            Place = TicketBoardRankPlace.End
        });

        result.WipWarning.ShouldBeFalse();
        result.BoardRank.ShouldBe(BoardRank.Append("U"));
        await harness.Moved.Received(1).PublishAsync(
            Arg.Is<TicketMovedPublication>(publication =>
                publication.BoardId == harness.BoardId
                && publication.FromRank == "M"
                && publication.ToRank == result.BoardRank
                && publication.PreviousWorkflowStatusId == harness.StatusId
                && publication.WorkflowStatusId == harness.StatusId),
            Arg.Any<CancellationToken>());
        await harness.Transitions.DidNotReceiveWithAnyArgs().SubmitTransitionAsync(default, default!);
    }

    [Fact]
    public async Task A_blocked_column_rejects_the_move_before_the_transition()
    {
        var harness = Harness(TicketBoardWipMode.Block, limit: 1, occupancy: 1);
        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.MoveAsync(new MoveTicketOnBoardInput
        {
            BoardId = harness.BoardId,
            TicketId = harness.Ticket.Id,
            ToWorkflowStatusId = harness.TargetStatusId,
            Place = TicketBoardRankPlace.End
        }));

        error.Code.ShouldBe(TicketingErrorCodes.BoardWipLimitBlocked);
        await harness.Transitions.DidNotReceiveWithAnyArgs().SubmitTransitionAsync(default, default!);
        await harness.Tickets.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);
        await harness.Moved.DidNotReceiveWithAnyArgs().PublishAsync(default!, default);
    }

    [Fact]
    public async Task A_warned_column_without_a_direct_transition_still_moves_and_sets_rank()
    {
        var harness = Harness(TicketBoardWipMode.Warn, limit: 1, occupancy: 1);
        harness.Tickets.FindLastBoardRankAsync(harness.ProjectId, harness.TargetStatusId, harness.Ticket.Id, Arg.Any<CancellationToken>())
            .Returns((string?)null);
        harness.Transitions.SubmitTransitionAsync(harness.Ticket.Id, Arg.Any<SubmitTicketTransitionInput>())
            .Returns(_ =>
            {
                typeof(Ticket).GetProperty(nameof(Ticket.WorkflowStatusId))!
                    .SetValue(harness.Ticket, harness.TargetStatusId);
                return new TicketDto { Id = harness.Ticket.Id };
            });

        var result = await harness.Service.MoveAsync(new MoveTicketOnBoardInput
        {
            BoardId = harness.BoardId,
            TicketId = harness.Ticket.Id,
            ToWorkflowStatusId = harness.TargetStatusId,
            Place = TicketBoardRankPlace.Start,
            Comment = "Ready"
        });

        result.WipWarning.ShouldBeTrue();
        result.BoardRank.ShouldBe(BoardRank.First());
        result.WorkflowStatusId.ShouldBe(harness.TargetStatusId);
        await harness.Transitions.DidNotReceiveWithAnyArgs().SubmitTransitionAsync(default, default!);
        await harness.Moved.Received(1).PublishAsync(
            Arg.Is<TicketMovedPublication>(publication =>
                publication.TicketId == harness.Ticket.Id
                && publication.BoardId == harness.BoardId
                && publication.FromRank == "M"
                && publication.ToRank == result.BoardRank
                && publication.PreviousWorkflowStatusId == harness.StatusId
                && publication.WorkflowStatusId == harness.TargetStatusId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Copy_keeps_the_column_wip_mode()
    {
        var open = Guid.NewGuid();
        var mapped = TicketBoardProjectCopy.MapColumns(
            [new TicketBoardColumnCopySource("open", 0, 2, TicketBoardWipMode.Block)],
            new Dictionary<string, Guid> { ["open"] = open },
            Guid.NewGuid);

        mapped.Single().WipMode.ShouldBe(TicketBoardWipMode.Block);
        mapped.Single().WipLimit.ShouldBe(2);
    }

    private static MoveHarness Harness(TicketBoardWipMode wipMode, int? limit, long occupancy)
    {
        var projectId = Guid.NewGuid();
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var statusId = workflow.Statuses.Single(status => status.Key == TicketWorkflowStatusKeys.New).Id;
        var targetStatusId = workflow.Statuses.Single(status => status.Key == TicketWorkflowStatusKeys.InProgress).Id;
        var ticket = new Ticket(Guid.NewGuid(), "HD-9", "Move me", "Body", TicketPriority.Normal, null, null, null, workflow, projectId);
        ticket.SetBoardRank("M");
        var boardId = Guid.NewGuid();
        var board = new TicketBoard(boardId, null, projectId, "Service", true);
        board.AddColumn(Guid.NewGuid(), statusId, 0, null);
        board.AddColumn(Guid.NewGuid(), targetStatusId, 1, limit, wipMode);

        var boards = Substitute.For<ITicketBoardRepository>();
        boards.GetAsync(boardId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(board);
        var tickets = Substitute.For<ITicketRepository>();
        tickets.GetAsync(ticket.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ticket);
        tickets.UpdateAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Ticket>());
        tickets.CountInColumnAsync(projectId, targetStatusId, Arg.Any<CancellationToken>()).Returns(occupancy);
        var transitions = Substitute.For<ITicketAppService>();
        var moved = Substitute.For<ITicketMovedPublisher>();
        var services = new ServiceCollection();
        services.AddSingleton(moved);
        var service = new TicketBoardMoveAppService(boards, tickets, transitions)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
        return new MoveHarness(service, tickets, transitions, moved, ticket, projectId, boardId, statusId, targetStatusId);
    }

    private sealed record MoveHarness(
        TicketBoardMoveAppService Service,
        ITicketRepository Tickets,
        ITicketAppService Transitions,
        ITicketMovedPublisher Moved,
        Ticket Ticket,
        Guid ProjectId,
        Guid BoardId,
        Guid StatusId,
        Guid TargetStatusId);
}
