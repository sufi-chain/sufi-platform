using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Board;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Admin;

public partial class TicketBoardPage
{
    private async Task OnLiveTicketAsync(TicketingRealtimeEventDto change)
    {
        if (_board == null || !TicketBoardLivePlacement.AddressesProject(change, _projectId))
        {
            return;
        }

        if (TicketBoardLiveSync.NeedsServerReload(
                _quickFilter.HasAny || !string.IsNullOrWhiteSpace(_board.Query),
                _columns.Select(column => column.StatusId),
                change))
        {
            await ReloadWatchedBoardAsync();
            return;
        }

        var keywordActive = !string.IsNullOrWhiteSpace(_keyword);
        TicketDto? fetched = null;
        var found = false;
        if (change.Kind != TicketingRealtimeKind.Deleted)
        {
            try
            {
                fetched = await Tickets.GetAsync(change.TicketId);
                found = true;
            }
            catch (Exception exception) when (exception is EntityNotFoundException or AbpAuthorizationException)
            {
                found = false;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Logger.LogDebug(exception, "Ticketing board could not refresh ticket {TicketId}.", change.TicketId);
                return;
            }
        }

        var projectMatches = found && TicketBoardLivePlacement.BelongsToProject(fetched!.ProjectId, _projectId);
        var keywordMatches = found
            && IncludesSprint(fetched!)
            && TicketBoardLivePlacement.MatchesKeyword(fetched!.Number, fetched.Subject, _keyword);
        var leftThisProject = change.LeftProject
            && TicketBoardLivePlacement.BelongsToProject(change.PreviousProjectId, _projectId)
            && !TicketBoardLivePlacement.BelongsToProject(change.ProjectId, _projectId);
        var visibility = TicketBoardLivePlacement.Visibility(
            change.Kind,
            found,
            projectMatches,
            keywordMatches,
            keywordActive,
            leftThisProject);
        var row = visibility == TicketBoardLiveVisibility.Show ? ToLiveRow(fetched!) : null;
        var statusId = change.PreviousWorkflowStatusId ?? change.WorkflowStatusId;
        var visible = TicketBoardLivePlacement.Apply(
            _columns,
            change.TicketId,
            row,
            statusId == Guid.Empty ? null : statusId,
            visibility == TicketBoardLiveVisibility.HideAndDropUnloaded,
            change.Kind == TicketingRealtimeKind.Created);
        foreach (var column in _columns)
        {
            TicketBoardLivePaging.RememberPrefix(column);
        }

        if (!visible)
        {
            _cards.Remove(change.TicketId);
            return;
        }

        RememberTitle(row!.Id, row.Number, row.Subject);
        if (_swimlane == TicketBoardSwimlaneKeys.Epic)
        {
            await LoadRelativesAsync();
        }

        await RefreshLiveCardAsync(change.TicketId, row);
    }

    private async Task ReloadWatchedBoardAsync()
    {
        if (_board == null)
        {
            return;
        }

        var fresh = await Boards.GetAsync(_board.Id);
        var index = _boardsList.FindIndex(item => item.Id == fresh.Id);
        if (index >= 0)
        {
            _boardsList[index] = fresh;
        }

        _board = fresh;
        await LoadTicketsAsync();
    }

    private async Task RefreshLiveCardAsync(Guid ticketId, TicketListDto row)
    {
        if (_board == null)
        {
            return;
        }

        try
        {
            var cards = await Layouts.GetCardsAsync(new GetTicketBoardCardsInput
            {
                BoardId = _board.Id,
                ProjectId = _board.ProjectId,
                TicketIds = [ticketId]
            });
            var card = cards.Cards.FirstOrDefault(item => item.TicketId == ticketId);
            if (card == null)
            {
                _cards[ticketId] = FallbackCard(row);
                return;
            }

            card.AssigneeName ??= row.AssignedAgentName;
            card.TypeName ??= row.IssueTypeName;
            _cards[ticketId] = card;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogDebug(exception, "Ticketing board card refresh failed for ticket {TicketId}.", ticketId);
            _cards[ticketId] = FallbackCard(row);
        }
    }

    private bool IncludesSprint(TicketDto ticket)
    {
        if (!SprintFilter || _sprintHeader == null)
        {
            return true;
        }

        if (_sprintHeader.Backlog)
        {
            return ticket.SprintId is null || ticket.SprintId == Guid.Empty;
        }

        return _sprintHeader.SprintId.HasValue && ticket.SprintId == _sprintHeader.SprintId;
    }

    private TicketListDto ToLiveRow(TicketDto ticket)
    {
        var existing = _columns.SelectMany(column => column.Tickets).FirstOrDefault(item => item.Id == ticket.Id);
        string? name = null;
        if (existing != null && existing.AssignedAgentId == ticket.AssignedAgentId)
        {
            name = existing.AssignedAgentName;
        }
        else if (ticket.AssignedAgentId.HasValue)
        {
            name = _columns.SelectMany(column => column.Tickets)
                .FirstOrDefault(item => item.AssignedAgentId == ticket.AssignedAgentId)?.AssignedAgentName;
        }

        return new TicketListDto
        {
            Id = ticket.Id,
            Number = ticket.Number,
            Subject = ticket.Subject,
            WorkflowStatusId = ticket.WorkflowStatusId,
            BoardRank = ticket.BoardRank,
            Priority = ticket.Priority,
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = name,
            ProjectId = ticket.ProjectId,
            IssueTypeId = ticket.IssueTypeId,
            IssueTypeName = existing != null && existing.IssueTypeId == ticket.IssueTypeId
                ? existing.IssueTypeName
                : ticket.IssueTypeId is Guid typeId && _typeNames.TryGetValue(typeId, out var typeName) ? typeName : null,
            ParentTicketId = ticket.ParentTicketId
        };
    }

    private static TicketBoardCardModelDto FallbackCard(TicketListDto row) => new()
    {
        TicketId = row.Id,
        Key = row.Number,
        Title = row.Subject,
        Priority = row.Priority,
        AssignedAgentId = row.AssignedAgentId,
        AssigneeName = row.AssignedAgentName,
        TypeName = row.IssueTypeName,
        EstimatePoints = row.StoryPoints
    };
}
