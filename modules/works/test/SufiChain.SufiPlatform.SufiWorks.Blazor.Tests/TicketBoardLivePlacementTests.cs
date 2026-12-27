using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Board;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class TicketBoardLivePlacementTests
{
    [Fact]
    public void Create_inserts_into_an_empty_column_by_rank()
    {
        var status = Guid.NewGuid();
        var column = Live(status, total: 0);
        var created = Row(Guid.NewGuid(), status, "m", "T-1", "Alpha");

        var visible = TicketBoardLivePlacement.Apply([column], created.Id, created, previousStatusId: null, dropUnloaded: false, isNew: true);

        visible.ShouldBeTrue();
        column.TotalCount.ShouldBe(1);
        column.Tickets.Single().Id.ShouldBe(created.Id);
    }

    [Fact]
    public void Rank_change_reorders_a_loaded_card()
    {
        var status = Guid.NewGuid();
        var first = Row(Guid.NewGuid(), status, "a", "T-1", "First");
        var second = Row(Guid.NewGuid(), status, "m", "T-2", "Second");
        var column = Live(status, total: 2, first, second);
        var moved = Row(second.Id, status, "A", "T-2", "Second");

        var visible = TicketBoardLivePlacement.Apply([column], second.Id, moved, status, dropUnloaded: false, isNew: false);

        visible.ShouldBeTrue();
        column.TotalCount.ShouldBe(2);
        column.Tickets.Select(item => item.Id).ShouldBe([second.Id, first.Id]);
        column.Tickets[0].BoardRank.ShouldBe("A");
    }

    [Fact]
    public void Status_change_moves_the_card_and_both_counts()
    {
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var ticket = Row(Guid.NewGuid(), from, "m", "T-3", "Move");
        var source = Live(from, total: 1, ticket);
        var destination = Live(to, total: 0);

        var moved = Row(ticket.Id, to, "m", "T-3", "Move");
        var visible = TicketBoardLivePlacement.Apply([source, destination], ticket.Id, moved, from, dropUnloaded: false, isNew: false);

        visible.ShouldBeTrue();
        source.Tickets.ShouldBeEmpty();
        source.TotalCount.ShouldBe(0);
        destination.TotalCount.ShouldBe(1);
        destination.Tickets.Single().Id.ShouldBe(ticket.Id);
    }

    [Fact]
    public void Update_replaces_the_loaded_card_in_place()
    {
        var status = Guid.NewGuid();
        var ticket = Row(Guid.NewGuid(), status, "m", "T-4", "Old");
        var column = Live(status, total: 1, ticket);
        var updated = Row(ticket.Id, status, "m", "T-4", "New title");

        var visible = TicketBoardLivePlacement.Apply([column], ticket.Id, updated, status, dropUnloaded: false, isNew: false);

        visible.ShouldBeTrue();
        column.TotalCount.ShouldBe(1);
        column.Tickets.Single().Subject.ShouldBe("New title");
    }

    [Fact]
    public void Delete_removes_a_loaded_card()
    {
        var status = Guid.NewGuid();
        var ticket = Row(Guid.NewGuid(), status, "m", "T-5", "Gone");
        var column = Live(status, total: 2, ticket);

        var visible = TicketBoardLivePlacement.Apply([column], ticket.Id, ticket: null, status, dropUnloaded: true, isNew: false);

        visible.ShouldBeFalse();
        column.Tickets.ShouldBeEmpty();
        column.TotalCount.ShouldBe(1);
    }

    [Fact]
    public void Delete_of_an_unloaded_card_drops_the_column_count_only_when_asked()
    {
        var status = Guid.NewGuid();
        var loaded = Row(Guid.NewGuid(), status, "a", "T-6", "Stay");
        var column = Live(status, total: 4, loaded);
        var hidden = Guid.NewGuid();

        TicketBoardLivePlacement.Apply([column], hidden, ticket: null, status, dropUnloaded: false, isNew: false);
        column.TotalCount.ShouldBe(4);

        TicketBoardLivePlacement.Apply([column], hidden, ticket: null, status, dropUnloaded: true, isNew: false);
        column.TotalCount.ShouldBe(3);
        column.Tickets.Single().Id.ShouldBe(loaded.Id);
    }

    [Fact]
    public void A_new_card_past_the_loaded_window_counts_without_showing()
    {
        var status = Guid.NewGuid();
        var loaded = Row(Guid.NewGuid(), status, "a", "T-7", "Shown");
        var column = Live(status, total: 3, loaded);
        var created = Row(Guid.NewGuid(), status, "z", "T-8", "Later");

        var visible = TicketBoardLivePlacement.Apply([column], created.Id, created, previousStatusId: null, dropUnloaded: false, isNew: true);

        visible.ShouldBeFalse();
        column.TotalCount.ShouldBe(4);
        column.Tickets.Single().Id.ShouldBe(loaded.Id);
    }

    [Fact]
    public void Keyword_and_project_decide_whether_a_card_stays()
    {
        var project = Guid.NewGuid();
        TicketBoardLivePlacement.BelongsToProject(project, project).ShouldBeTrue();
        TicketBoardLivePlacement.BelongsToProject(Guid.NewGuid(), project).ShouldBeFalse();
        TicketBoardLivePlacement.BelongsToProject(null, Guid.Empty).ShouldBeTrue();
        TicketBoardLivePlacement.MatchesKeyword("T-9", "Printer", "print").ShouldBeTrue();
        TicketBoardLivePlacement.MatchesKeyword("T-9", "Printer", "other").ShouldBeFalse();
        TicketBoardLivePlacement.Visibility(TicketingRealtimeKind.Deleted, fetched: false, projectMatches: false, keywordMatches: false, keywordActive: true)
            .ShouldBe(TicketBoardLiveVisibility.HideLoadedOnly);
        TicketBoardLivePlacement.Visibility(TicketingRealtimeKind.Updated, fetched: true, projectMatches: false, keywordMatches: true, keywordActive: false)
            .ShouldBe(TicketBoardLiveVisibility.HideAndDropUnloaded);
        TicketBoardLivePlacement.Visibility(TicketingRealtimeKind.Created, fetched: true, projectMatches: true, keywordMatches: true, keywordActive: false)
            .ShouldBe(TicketBoardLiveVisibility.Show);
    }

    [Fact]
    public void A_project_change_addresses_the_previous_project_and_drops_the_card()
    {
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var change = new TicketingRealtimeEventDto
        {
            ProjectId = to,
            PreviousProjectId = from,
            LeftProject = true
        };

        TicketBoardLivePlacement.AddressesProject(change, from).ShouldBeTrue();
        TicketBoardLivePlacement.AddressesProject(change, to).ShouldBeTrue();
        TicketBoardLivePlacement.AddressesProject(change, Guid.NewGuid()).ShouldBeFalse();
        TicketBoardLivePlacement.AddressesProject(new TicketingRealtimeEventDto { ProjectId = to }, from).ShouldBeFalse();
        TicketBoardLivePlacement.Visibility(
                TicketingRealtimeKind.Updated,
                fetched: false,
                projectMatches: false,
                keywordMatches: false,
                keywordActive: true,
                leftThisProject: true)
            .ShouldBe(TicketBoardLiveVisibility.HideAndDropUnloaded);
    }

    [Fact]
    public void A_second_watcher_reloads_a_move_into_a_column_it_has_not_loaded()
    {
        var project = Guid.NewGuid();
        var open = Guid.NewGuid();
        var assigned = Guid.NewGuid();
        var change = new TicketingRealtimeEventDto
        {
            Kind = TicketingRealtimeKind.Moved,
            ProjectId = project,
            PreviousWorkflowStatusId = open,
            WorkflowStatusId = assigned,
            TicketId = Guid.NewGuid()
        };

        var firstWatcher = new[] { open, assigned };
        var secondWatcher = new[] { open };

        TicketBoardLiveSync.NeedsServerReload(hasQueryOrFilter: true, firstWatcher, change).ShouldBeTrue();
        TicketBoardLiveSync.NeedsServerReload(hasQueryOrFilter: true, secondWatcher, change).ShouldBeTrue();
        TicketBoardLiveSync.NeedsServerReload(hasQueryOrFilter: false, secondWatcher, change).ShouldBeTrue();
        TicketBoardLiveSync.NeedsServerReload(hasQueryOrFilter: false, firstWatcher, change).ShouldBeFalse();

        var serverColumns = new[] { open, assigned };
        var placed = TicketBoardLivePlacement.Apply(
            serverColumns.Select(status => Live(status, total: status == assigned ? 0 : 1)).ToList(),
            change.TicketId,
            Row(change.TicketId, assigned, "m", "HD-1", "Board smoke"),
            open,
            dropUnloaded: false,
            isNew: false);

        placed.ShouldBeTrue();
    }

    [Fact]
    public void Null_ranks_sort_before_letters()
    {
        TicketBoardLivePlacement.CompareRank(null, "a").ShouldBeLessThan(0);
        TicketBoardLivePlacement.CompareRank("a", "b").ShouldBeLessThan(0);
        TicketBoardLivePlacement.CompareRank("b", "a").ShouldBeGreaterThan(0);
    }

    private static LiveColumn Live(Guid status, long total, params TicketListDto[] tickets)
    {
        var column = new LiveColumn { StatusId = status, TotalCount = total };
        column.Tickets.AddRange(tickets);
        return column;
    }

    private static TicketListDto Row(Guid id, Guid status, string? rank, string number, string subject) => new()
    {
        Id = id,
        WorkflowStatusId = status,
        BoardRank = rank,
        Number = number,
        Subject = subject
    };

    private sealed class LiveColumn : ITicketBoardLiveColumn
    {
        public Guid StatusId { get; init; }

        public long TotalCount { get; set; }

        public int ServerSkip { get; set; }

        public List<TicketListDto> Tickets { get; } = [];
    }
}
