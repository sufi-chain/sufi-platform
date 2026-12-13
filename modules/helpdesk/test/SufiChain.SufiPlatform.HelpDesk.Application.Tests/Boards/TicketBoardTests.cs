using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardTests
{
    [Fact]
    public void A_project_keeps_several_boards_and_one_default_column_map()
    {
        var projectId = Guid.NewGuid();
        var primary = new TicketBoard(Guid.NewGuid(), null, projectId, "Service", isDefault: true, query: "priority = High");
        var backlog = new TicketBoard(Guid.NewGuid(), null, projectId, "Backlog", isDefault: false);
        var open = Guid.NewGuid();
        var done = Guid.NewGuid();
        primary.AddColumn(Guid.NewGuid(), open, 0, wipLimit: 3);
        primary.AddColumn(Guid.NewGuid(), done, 1, wipLimit: null);

        primary.ProjectId.ShouldBe(backlog.ProjectId);
        primary.IsDefault.ShouldBeTrue();
        backlog.IsDefault.ShouldBeFalse();
        primary.Query.ShouldBe("priority = High");
        primary.Kind.ShouldBe(TicketBoardKind.Kanban);
        primary.SetKind(TicketBoardKind.Scrum);
        primary.Kind.ShouldBe(TicketBoardKind.Scrum);
        primary.Columns.Count.ShouldBe(2);
        Should.Throw<BusinessException>(() => primary.AddColumn(Guid.NewGuid(), open, 2, null))
            .Code.ShouldBe(TicketingErrorCodes.BoardColumnDuplicate);

        var replacement = Guid.NewGuid();
        primary.SyncColumns(
        [
            new TicketBoardColumnChange(primary.Columns.First().Id, open, 1, 5),
            new TicketBoardColumnChange(replacement, done, 0, null)
        ]);
        primary.Columns.Select(column => column.WorkflowStatusId).ShouldBe(new[] { open, done }, ignoreOrder: true);
        primary.Columns.Single(column => column.WorkflowStatusId == open).WipLimit.ShouldBe(5);
        backlog.SetQuery("  ");
        backlog.Query.ShouldBeNull();
        backlog.Rename("Queue");
        backlog.Name.ShouldBe("Queue");
    }

    [Fact]
    public void Ranks_stay_between_their_neighbours_without_renumbering()
    {
        var first = BoardRank.First();
        var second = BoardRank.Between(first, null);
        var middle = BoardRank.Between(first, second);
        string.CompareOrdinal(first, middle).ShouldBeLessThan(0);
        string.CompareOrdinal(middle, second).ShouldBeLessThan(0);
        first.ShouldBe(BoardRank.First());
    }

    [Fact]
    public void RestrictToProjectIds_hides_another_project()
    {
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var boards = new[]
        {
            new TicketBoard(Guid.NewGuid(), null, allowed, "Mine", true),
            new TicketBoard(Guid.NewGuid(), null, denied, "Theirs", true)
        };
        var scope = HelpDeskProjectAccessScope.Restricted([allowed]);
        scope.RestrictToProjectIds.ShouldNotBeNull();
        var visible = boards.Where(board => scope.RestrictToProjectIds!.Contains(board.ProjectId)).ToList();
        visible.Select(board => board.Name).ShouldBe(["Mine"]);
        Should.Throw<Volo.Abp.Authorization.AbpAuthorizationException>(() => scope.Ensure(denied));
    }

    [Fact]
    public void Create_edit_and_delete_require_ManageBoards()
    {
        Authorize(nameof(TicketBoardAppService.CreateAsync)).ShouldBe(TicketingPermissions.ManageBoards);
        Authorize(nameof(TicketBoardAppService.UpdateAsync)).ShouldBe(TicketingPermissions.ManageBoards);
        Authorize(nameof(TicketBoardAppService.DeleteAsync)).ShouldBe(TicketingPermissions.ManageBoards);
        Authorize(nameof(TicketBoardAppService.SaveQueryAsync)).ShouldBe(TicketingPermissions.ManageBoards);
        Authorize(nameof(TicketBoardAppService.GetListAsync)).ShouldBe(TicketingPermissions.Tickets.Default);
    }

    [Fact]
    public void A_negative_wip_limit_is_rejected()
    {
        var board = new TicketBoard(Guid.NewGuid(), null, Guid.NewGuid(), "Service", true);
        Should.Throw<BusinessException>(() => board.AddColumn(Guid.NewGuid(), Guid.NewGuid(), 0, -1))
            .Code.ShouldBe(TicketingErrorCodes.BoardWipLimitInvalid);
    }

    private static string Authorize(string method) =>
        typeof(TicketBoardAppService).GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()!.Policy!;
}
