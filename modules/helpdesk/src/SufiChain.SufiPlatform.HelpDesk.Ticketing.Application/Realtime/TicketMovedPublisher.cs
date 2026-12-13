using SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

public static class TicketMovedPublicationMapper
{
    public static TicketMovedPublication From(
        Ticket ticket,
        Guid? previousWorkflowStatusId,
        string? fromRank = null,
        string? toRank = null,
        Guid? boardId = null,
        DateTime? occurredAt = null)
    {
        return new TicketMovedPublication
        {
            TicketId = ticket.Id,
            TicketNumber = ticket.Number,
            ProjectId = ticket.ProjectId,
            TenantId = ticket.TenantId,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            WorkflowStatusId = ticket.WorkflowStatusId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            AssigneeId = ticket.AssignedAgentId,
            RequesterUserId = ticket.RequesterUserId,
            BoardId = boardId,
            FromRank = fromRank ?? ticket.BoardRank,
            ToRank = toRank ?? ticket.BoardRank,
            PreviousWorkflowStatusId = previousWorkflowStatusId,
            LeftProject = ticket.HasProjectMove && ticket.ProjectMovedFrom != ticket.ProjectId,
            PreviousProjectId = ticket.HasProjectMove ? ticket.ProjectMovedFrom : null,
            OccurredAt = occurredAt ?? DateTime.UtcNow
        };
    }
}

/// <summary>
/// Queues one <see cref="TicketMovedEto"/> per ticket on the current unit of work.
/// Later calls in that unit of work update the same instance before it is saved.
/// </summary>
public class TicketMovedPublisher : ITicketMovedPublisher, ITransientDependency
{
    public const string ItemPrefix = "SufiHelpDesk.TicketMoved:";

    private readonly IDistributedEventBus _bus;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public TicketMovedPublisher(IDistributedEventBus bus, IUnitOfWorkManager unitOfWorkManager)
    {
        _bus = bus;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual async Task PublishAsync(TicketMovedPublication publication, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var uow = _unitOfWorkManager.Current;
        if (uow == null)
        {
            await _bus.PublishAsync(ToEto(publication, Guid.NewGuid()));
            return;
        }

        var key = ItemPrefix + publication.TicketId.ToString("N");
        if (uow.Items.TryGetValue(key, out var existing) && existing is TicketMovedEto queued)
        {
            Merge(queued, publication);
            return;
        }

        var eto = ToEto(publication, Guid.NewGuid());
        uow.Items[key] = eto;
        await _bus.PublishAsync(eto);
    }

    internal static void Merge(TicketMovedEto target, TicketMovedPublication incoming)
    {
        var incomingRankMove = !string.Equals(incoming.FromRank, incoming.ToRank, StringComparison.Ordinal);
        var storedRankMove = !string.Equals(target.FromRank, target.ToRank, StringComparison.Ordinal);
        if (incomingRankMove || !storedRankMove)
        {
            target.FromRank = incoming.FromRank;
            target.ToRank = incoming.ToRank;
        }

        if (incoming.PreviousWorkflowStatusId is Guid previous && previous != incoming.WorkflowStatusId)
        {
            target.PreviousWorkflowStatusId = previous;
        }
        else if (target.PreviousWorkflowStatusId == null)
        {
            target.PreviousWorkflowStatusId = incoming.PreviousWorkflowStatusId;
        }

        if (incoming.LeftProject)
        {
            target.LeftProject = true;
            target.PreviousProjectId ??= incoming.PreviousProjectId;
        }

        target.TicketNumber = incoming.TicketNumber;
        target.ProjectId = incoming.ProjectId;
        target.TenantId = incoming.TenantId;
        target.CategoryId = incoming.CategoryId;
        target.Priority = incoming.Priority;
        target.WorkflowStatusId = incoming.WorkflowStatusId;
        target.OrganizationUnitId = incoming.OrganizationUnitId;
        target.AssigneeId = incoming.AssigneeId;
        target.RequesterUserId = incoming.RequesterUserId;
        target.BoardId = incoming.BoardId ?? target.BoardId;
        target.OccurredAt = incoming.OccurredAt;
    }

    private static TicketMovedEto ToEto(TicketMovedPublication publication, Guid id)
    {
        return new TicketMovedEto
        {
            Id = id,
            TicketId = publication.TicketId,
            TicketNumber = publication.TicketNumber,
            ProjectId = publication.ProjectId,
            TenantId = publication.TenantId,
            CategoryId = publication.CategoryId,
            Priority = publication.Priority,
            WorkflowStatusId = publication.WorkflowStatusId,
            OrganizationUnitId = publication.OrganizationUnitId,
            AssigneeId = publication.AssigneeId,
            RequesterUserId = publication.RequesterUserId,
            BoardId = publication.BoardId,
            FromRank = publication.FromRank,
            ToRank = publication.ToRank,
            PreviousWorkflowStatusId = publication.PreviousWorkflowStatusId,
            LeftProject = publication.LeftProject,
            PreviousProjectId = publication.PreviousProjectId,
            OccurredAt = publication.OccurredAt
        };
    }
}
