using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketBoardPageTests
{
    [Fact]
    public void Board_page_renders_cards_for_the_saved_board_id()
    {
        var page = Read("Pages/Admin/TicketBoardPage.razor");
        var code = Read("Pages/Admin/TicketBoardPage.razor.cs");

        page.ShouldContain("<TicketBoardColumnBody ");
        page.ShouldContain("CascadingValue");
        var column = Read("Components/Board/TicketBoardColumnBody.razor");
        column.ShouldContain("<TicketBoardCard ");
        column.ShouldContain("Ticketing:BoardMove");
        page.ShouldContain("<BoardPointerSort ");
        code.ShouldContain("GetOrCreateAsync");
        code.ShouldContain("GetCardsAsync");
        code.ShouldContain("BoardId = boardId");
        code.ShouldContain("_board.Id");
        code.ShouldNotContain("Guid.NewGuid");
    }

    [Fact]
    public void Scrum_board_shows_the_sprint_header_and_kanban_does_not_filter()
    {
        var page = Read("Pages/Admin/TicketBoardPage.razor");
        var code = Read("Pages/Admin/TicketBoardPage.razor.cs");
        var header = Read("Components/Board/TicketBoardSprintHeader.razor");
        var headerCode = Read("Components/Board/TicketBoardSprintHeader.razor.cs");
        var settings = Read("Pages/Admin/TicketBoardSettings.razor");
        var backlog = Read("Pages/Admin/Backlog.razor.cs");
        var live = Read("Pages/Admin/TicketBoardPage.Live.cs");

        page.ShouldContain("<TicketBoardSprintHeader ");
        code.ShouldContain("TicketBoardKind.Scrum");
        code.ShouldContain("_sprintHeader = null");
        code.ShouldContain("BacklogOnly");
        code.ShouldContain("SprintId");
        header.ShouldContain("Ticketing:BoardSprintProgress");
        header.ShouldContain("Ticketing:StartSprint");
        header.ShouldContain("Ticketing:CompleteSprint");
        headerCode.ShouldContain("TicketingMenus.BacklogUrl");
        headerCode.ShouldContain("sprintId=");
        headerCode.ShouldContain("StartAsync");
        headerCode.ShouldContain("CompleteAsync");
        settings.ShouldContain("Ticketing:BoardKind");
        settings.ShouldContain("TicketBoardKind.Scrum");
        backlog.ShouldContain("sprintId");
        live.ShouldContain("IncludesSprint");
    }

    [Fact]
    public void Board_page_enables_epic_lanes_quick_filters_saved_query_and_ai_menus()
    {
        var page = Read("Pages/Admin/TicketBoardPage.razor");
        var code = Read("Pages/Admin/TicketBoardPage.razor.cs");

        page.ShouldContain("TicketBoardSwimlaneKeys.Epic");
        page.ShouldContain("TicketBoardSwimlaneKeys.IssueType");
        page.ShouldContain("<TicketBoardQuickFilters ");
        page.ShouldContain("<TicketBoardAiMenu ");
        Read("Components/Board/TicketBoardColumnBody.razor").ShouldContain("<TicketBoardCardMenu ");
        page.ShouldContain("Ticketing:BoardQueryApplied");
        code.ShouldContain("GetColumnAsync");
        code.ShouldContain("SavedQuery = _board?.Query");
        code.ShouldContain("GetAncestorsAsync");
        code.ShouldNotContain("TicketBoardSwimlaneKeys.Epic or TicketBoardSwimlaneKeys.IssueType");
        page.ShouldContain("CanSave=");
        page.ShouldContain("SaveQuickFilterAsync");
        Read("Components/Board/TicketBoardQuickFilters.razor").ShouldContain("Ticketing:BoardQuickFilterSave");
        code.ShouldContain("SaveQueryAsync");
        code.ShouldContain("TicketBoardQuickFilterJql.Read");
    }

    [Fact]
    public void Board_page_watches_the_project_and_leaves_on_dispose()
    {
        var page = Read("Pages/Admin/TicketBoardPage.razor");
        var live = Read("Components/Board/TicketBoardLive.razor.cs");
        var apply = Read("Pages/Admin/TicketBoardPage.Live.cs");
        var code = Read("Pages/Admin/TicketBoardPage.razor.cs");

        page.ShouldContain("<TicketBoardLive ");
        page.ShouldContain("OnLiveTicketAsync");
        live.ShouldContain("WatchProjectAsync");
        live.ShouldContain("AddressesProject");
        live.ShouldContain("await Changed.InvokeAsync");
        live.ShouldContain("UnwatchProjectAsync");
        live.ShouldContain("DisposeAsyncCore");
        apply.ShouldContain("TicketingRealtimeKind.Deleted");
        apply.ShouldContain("TicketingRealtimeKind.Created");
        apply.ShouldContain("GetAsync");
        apply.ShouldContain("AddressesProject");
        apply.ShouldContain("NeedsServerReload");
        apply.ShouldContain("ReloadWatchedBoardAsync");
        apply.ShouldContain("GetAsync");
        apply.ShouldContain("RememberPrefix");
        code.ShouldContain("SkipCount = column.Tickets.Count");
        code.ShouldContain("AppendPage");
    }

    [Fact]
    public void Board_settings_project_list_and_copy_require_Projects_Default()
    {
        var page = Read("Pages/Admin/TicketBoardSettings.razor");
        var code = Read("Pages/Admin/TicketBoardSettings.razor.cs");
        var layouts = Read("Pages/Admin/BoardCardLayouts.razor.cs");

        code.ShouldContain("HelpDeskPermissions.Projects.Default");
        code.ShouldContain("CopyToProjectAsync");
        page.ShouldContain("_canListProjects && _boardId != Guid.Empty");
        layouts.ShouldContain("HelpDeskPermissions.Projects.Default");
        layouts.ShouldContain("boardId == Guid.Empty");
    }

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules",
                "helpdesk",
                "src",
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor",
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
