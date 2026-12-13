using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketBoardMoveAppService : SufiApplicationService, ITicketBoardMoveAppService
{
    private readonly ITicketBoardRepository _boards;
    private readonly ITicketRepository _tickets;
    private readonly ITicketAppService _ticketAppService;

    public TicketBoardMoveAppService(
        ITicketBoardRepository boards,
        ITicketRepository tickets,
        ITicketAppService ticketAppService)
    {
        _boards = boards;
        _tickets = tickets;
        _ticketAppService = ticketAppService;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardMoveResultDto> MoveAsync(MoveTicketOnBoardInput input)
    {
        var board = await _boards.GetAsync(input.BoardId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, board.ProjectId);
        var column = board.Columns.FirstOrDefault(item => item.WorkflowStatusId == input.ToWorkflowStatusId)
            ?? throw new BusinessException(TicketingErrorCodes.BoardColumnNotFound)
                .WithData(nameof(input.ToWorkflowStatusId), input.ToWorkflowStatusId);

        var ticket = await _tickets.GetAsync(input.TicketId);
        if (ticket.ProjectId != board.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.BoardMoveTargetInvalid)
                .WithData(nameof(Ticket.ProjectId), ticket.ProjectId);
        }

        var fromStatus = ticket.WorkflowStatusId;
        var fromRank = ticket.BoardRank;
        var entering = fromStatus != column.WorkflowStatusId;
        if (!entering && input.Place == TicketBoardRankPlace.Before && input.BeforeTicketId == ticket.Id)
        {
            return Result(ticket, wipWarning: false);
        }

        var warning = false;
        if (entering)
        {
            var occupancy = await _tickets.CountInColumnAsync(board.ProjectId, column.WorkflowStatusId);
            var decision = TicketBoardWip.Evaluate(column.WipLimit, column.WipMode, occupancy, enteringColumn: true);
            if (decision == TicketBoardWipDecision.Block)
            {
                throw new BusinessException(TicketingErrorCodes.BoardWipLimitBlocked)
                    .WithData(nameof(TicketBoardColumn.WipLimit), column.WipLimit);
            }

            warning = decision == TicketBoardWipDecision.Warn;
            ticket = await EnterColumnAsync(ticket, column.WorkflowStatusId, input);
        }

        var rank = await ResolveRankAsync(board.ProjectId, column.WorkflowStatusId, ticket.Id, input);
        var rankChanged = !string.Equals(ticket.BoardRank, rank, StringComparison.Ordinal);
        if (entering || rankChanged)
        {
            ticket.SetBoardRank(rank);
            await _tickets.UpdateAsync(ticket, autoSave: true);
            await LazyServiceProvider.LazyGetRequiredService<ITicketMovedPublisher>().PublishAsync(
                TicketMovedPublicationMapper.From(ticket, fromStatus, fromRank, rank, board.Id));
        }

        return Result(ticket, warning);
    }

    protected virtual async Task<Ticket> EnterColumnAsync(Ticket ticket, Guid toStatusId, MoveTicketOnBoardInput input)
    {
        if (ticket.TryGetBoundStatus() == null)
        {
            var workflows = LazyServiceProvider.LazyGetRequiredService<ITicketWorkflowRepository>();
            var loaded = await workflows.FindByStatusIdAsync(ticket.WorkflowStatusId)
                ?? throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound)
                    .WithData(nameof(Ticket.WorkflowStatusId), ticket.WorkflowStatusId);
            ticket.Bind(loaded);
        }

        var workflow = ticket.RequireWorkflow();
        if (workflow.FindTransition(ticket.WorkflowStatusId, toStatusId) != null)
        {
            await _ticketAppService.SubmitTransitionAsync(ticket.Id, new SubmitTicketTransitionInput
            {
                ToStatusId = toStatusId,
                Comment = input.Comment,
                Fields = input.Fields
            });
            return await _tickets.GetAsync(ticket.Id);
        }

        var target = workflow.FindStatus(toStatusId)
            ?? throw new BusinessException(TicketingErrorCodes.BoardColumnNotFound)
                .WithData(nameof(toStatusId), toStatusId);
        ticket.AdminMoveTo(target, DateTime.UtcNow);
        return ticket;
    }

    protected virtual async Task<string> ResolveRankAsync(
        Guid? projectId,
        Guid workflowStatusId,
        Guid ticketId,
        MoveTicketOnBoardInput input)
    {
        if (input.Place == TicketBoardRankPlace.Start)
        {
            var first = await _tickets.FindFirstBoardRankAsync(projectId, workflowStatusId, ticketId);
            return BoardRank.Prepend(first);
        }

        if (input.Place == TicketBoardRankPlace.End ||
            input.BeforeTicketId is not Guid anchorId ||
            anchorId == Guid.Empty ||
            anchorId == ticketId)
        {
            var last = await _tickets.FindLastBoardRankAsync(projectId, workflowStatusId, ticketId);
            return BoardRank.Append(last);
        }

        var anchor = await _tickets.GetAsync(anchorId);
        if (anchor.ProjectId != projectId || anchor.WorkflowStatusId != workflowStatusId)
        {
            throw new BusinessException(TicketingErrorCodes.BoardMoveTargetInvalid)
                .WithData(nameof(input.BeforeTicketId), anchorId);
        }

        if (string.IsNullOrEmpty(anchor.BoardRank))
        {
            var last = await _tickets.FindLastBoardRankAsync(projectId, workflowStatusId, ticketId);
            return BoardRank.Append(last);
        }

        var previous = await _tickets.FindBoardRankBeforeAsync(projectId, workflowStatusId, anchor.BoardRank, ticketId);
        return BoardRank.Between(previous, anchor.BoardRank);
    }

    private static TicketBoardMoveResultDto Result(Ticket ticket, bool wipWarning) => new()
    {
        TicketId = ticket.Id,
        WorkflowStatusId = ticket.WorkflowStatusId,
        BoardRank = ticket.BoardRank,
        WipWarning = wipWarning
    };
}
