using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public class TicketIssueLinkApplier : ITransientDependency
{
    private readonly ITicketIssueTypeRepository _types;
    private readonly ITicketRepository _tickets;

    public TicketIssueLinkApplier(ITicketIssueTypeRepository types, ITicketRepository tickets)
    {
        _types = types;
        _tickets = tickets;
    }

    public virtual async Task ApplyAsync(
        Ticket ticket,
        bool setType,
        Guid? issueTypeId,
        bool setParent,
        Guid? parentTicketId,
        CancellationToken cancellationToken = default)
    {
        if (setType)
        {
            if (!issueTypeId.HasValue)
            {
                ticket.SetIssueType(null);
            }
            else
            {
                var type = await _types.GetAsync(issueTypeId.Value, cancellationToken: cancellationToken);
                if (!ticket.ProjectId.HasValue || type.ProjectId != ticket.ProjectId)
                {
                    throw new BusinessException(TicketingErrorCodes.IssueTypeProjectRequired);
                }

                ticket.SetIssueType(type.Id);
            }
        }

        if (!setParent)
        {
            if (setType)
            {
                await EnsureCurrentParentAsync(ticket, cancellationToken);
            }

            return;
        }

        if (!parentTicketId.HasValue)
        {
            ticket.SetParent(null);
            return;
        }

        var childType = await RequireChildTypeAsync(ticket, cancellationToken);
        var parent = await _tickets.FindAsync(parentTicketId.Value, cancellationToken: cancellationToken)
            ?? throw new BusinessException(TicketingErrorCodes.IssueParentNotFound).WithData("ParentTicketId", parentTicketId.Value);
        if (parent.IssueTypeId == null)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentLevel);
        }

        var parentType = await _types.GetAsync(parent.IssueTypeId.Value, cancellationToken: cancellationToken);
        var ancestors = await AncestorsAsync(parent, cancellationToken);
        TicketHierarchyRules.Ensure(ticket.Id, childType, parent.Id, parentType, ancestors);
        ticket.SetParent(parent.Id);
    }

    private async Task EnsureCurrentParentAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        if (!ticket.ParentTicketId.HasValue || !ticket.IssueTypeId.HasValue)
        {
            return;
        }

        var childType = await _types.GetAsync(ticket.IssueTypeId.Value, cancellationToken: cancellationToken);
        var parent = await _tickets.FindAsync(ticket.ParentTicketId.Value, cancellationToken: cancellationToken);
        if (parent?.IssueTypeId == null)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentLevel);
        }

        var parentType = await _types.GetAsync(parent.IssueTypeId.Value, cancellationToken: cancellationToken);
        var ancestors = await AncestorsAsync(parent, cancellationToken);
        TicketHierarchyRules.Ensure(ticket.Id, childType, parent.Id, parentType, ancestors);
    }

    private async Task<TicketIssueType> RequireChildTypeAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        if (!ticket.IssueTypeId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentLevel);
        }

        return await _types.GetAsync(ticket.IssueTypeId.Value, cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyList<Guid>> AncestorsAsync(Ticket parent, CancellationToken cancellationToken)
    {
        var chain = new List<Guid>();
        var seen = new HashSet<Guid>();
        Ticket? current = parent;
        while (current != null && chain.Count < TicketingConsts.MaxIssueHierarchyDepth)
        {
            if (!seen.Add(current.Id))
            {
                chain.Add(current.Id);
                break;
            }

            chain.Add(current.Id);
            if (!current.ParentTicketId.HasValue)
            {
                break;
            }

            current = await _tickets.FindAsync(current.ParentTicketId.Value, cancellationToken: cancellationToken);
        }

        return chain;
    }
}
