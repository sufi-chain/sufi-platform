using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Tickets;

public class TicketMovedPublisherTests
{
    [Fact]
    public async Task One_unit_of_work_merges_a_status_change_and_a_rank_move()
    {
        var ticketId = Guid.NewGuid();
        var fromStatus = Guid.NewGuid();
        var toStatus = Guid.NewGuid();
        var when = new DateTime(2026, 12, 3, 8, 0, 0, DateTimeKind.Utc);
        var items = new Dictionary<string, object>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.Items.Returns(items);
        var manager = Substitute.For<IUnitOfWorkManager>();
        manager.Current.Returns(uow);
        var bus = Substitute.For<IDistributedEventBus>();
        TicketMovedEto? queued = null;
        bus.PublishAsync(Arg.Do<TicketMovedEto>(eto => queued = eto), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        var publisher = new TicketMovedPublisher(bus, manager);

        await publisher.PublishAsync(new TicketMovedPublication
        {
            TicketId = ticketId,
            TicketNumber = "T-4",
            WorkflowStatusId = toStatus,
            PreviousWorkflowStatusId = fromStatus,
            FromRank = "m",
            ToRank = "m",
            OccurredAt = when
        });
        await publisher.PublishAsync(new TicketMovedPublication
        {
            TicketId = ticketId,
            TicketNumber = "T-4",
            WorkflowStatusId = toStatus,
            PreviousWorkflowStatusId = toStatus,
            FromRank = "a",
            ToRank = "z",
            BoardId = Guid.NewGuid(),
            OccurredAt = when.AddMinutes(1)
        });

        await bus.Received(1).PublishAsync(Arg.Any<TicketMovedEto>(), true, true);
        queued.ShouldNotBeNull();
        queued!.Id.ShouldNotBe(Guid.Empty);
        queued.PreviousWorkflowStatusId.ShouldBe(fromStatus);
        queued.WorkflowStatusId.ShouldBe(toStatus);
        queued.FromRank.ShouldBe("a");
        queued.ToRank.ShouldBe("z");
        queued.BoardId.ShouldNotBeNull();
        queued.OccurredAt.ShouldBe(when.AddMinutes(1));
        items.ContainsKey(TicketMovedPublisher.ItemPrefix + ticketId.ToString("N")).ShouldBeTrue();
    }

    [Fact]
    public async Task Without_a_unit_of_work_each_call_publishes()
    {
        var manager = Substitute.For<IUnitOfWorkManager>();
        manager.Current.Returns((IUnitOfWork?)null);
        var bus = Substitute.For<IDistributedEventBus>();
        var publisher = new TicketMovedPublisher(bus, manager);
        var ticketId = Guid.NewGuid();

        await publisher.PublishAsync(new TicketMovedPublication { TicketId = ticketId, TicketNumber = "T-1", ToRank = "a" });
        await publisher.PublishAsync(new TicketMovedPublication { TicketId = ticketId, TicketNumber = "T-1", ToRank = "b" });

        await bus.Received(2).PublishAsync(Arg.Any<TicketMovedEto>(), true, true);
    }

    [Fact]
    public void Status_transition_publishes_through_the_shared_move_publisher()
    {
        var source = Read("SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Tickets/TicketAppService.cs");
        var publish = source.IndexOf("await PublishMovedAsync(ticket, from.Id);", StringComparison.Ordinal);
        var method = source.IndexOf("protected virtual async Task PublishMovedAsync", StringComparison.Ordinal);

        publish.ShouldBeGreaterThan(0);
        method.ShouldBeGreaterThan(publish);
        source.ShouldContain("ITicketMovedPublisher");
        source.ShouldContain("TicketMovedPublicationMapper.From");
    }

    [Fact]
    public void Mapper_copies_the_ticket_and_keeps_an_explicit_rank_move()
    {
        var ticket = new Ticket(
            Guid.NewGuid(),
            "T-9",
            "Live",
            "Rank",
            TicketPriority.High,
            null,
            null,
            null,
            DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
        ticket.SetBoardRank("m");
        var boardId = Guid.NewGuid();
        var when = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);

        var publication = TicketMovedPublicationMapper.From(
            ticket,
            previousWorkflowStatusId: Guid.NewGuid(),
            fromRank: "a",
            toRank: "z",
            boardId: boardId,
            occurredAt: when);

        publication.TicketId.ShouldBe(ticket.Id);
        publication.TicketNumber.ShouldBe("T-9");
        publication.WorkflowStatusId.ShouldBe(ticket.WorkflowStatusId);
        publication.FromRank.ShouldBe("a");
        publication.ToRank.ShouldBe("z");
        publication.BoardId.ShouldBe(boardId);
        publication.OccurredAt.ShouldBe(when);
        publication.Priority.ShouldBe(TicketPriority.High);
    }

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules",
                "works",
                "src",
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
