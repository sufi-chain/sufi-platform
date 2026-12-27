using System.Linq.Expressions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Specifications;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Specifications;

public class TicketByStatusSpecification : Specification<Ticket>
{
    private readonly Guid _workflowStatusId;

    public TicketByStatusSpecification(Guid workflowStatusId)
    {
        _workflowStatusId = workflowStatusId;
    }

    public override Expression<Func<Ticket, bool>> ToExpression()
    {
        return ticket => ticket.WorkflowStatusId == _workflowStatusId;
    }
}

public class TicketByPrioritySpecification : Specification<Ticket>
{
    private readonly TicketPriority _priority;

    public TicketByPrioritySpecification(TicketPriority priority)
    {
        _priority = priority;
    }

    public override Expression<Func<Ticket, bool>> ToExpression()
    {
        return ticket => ticket.Priority == _priority;
    }
}

public class TicketByOrganizationUnitSpecification : Specification<Ticket>
{
    private readonly Guid _organizationUnitId;

    public TicketByOrganizationUnitSpecification(Guid organizationUnitId)
    {
        _organizationUnitId = organizationUnitId;
    }

    public override Expression<Func<Ticket, bool>> ToExpression()
    {
        return ticket => ticket.OrganizationUnitId == _organizationUnitId;
    }
}

public class TicketByAssigneeSpecification : Specification<Ticket>
{
    private readonly Guid _assigneeId;

    public TicketByAssigneeSpecification(Guid assigneeId)
    {
        _assigneeId = assigneeId;
    }

    public override Expression<Func<Ticket, bool>> ToExpression()
    {
        return ticket => ticket.AssignedAgentId == _assigneeId;
    }
}

public class OpenTicketByAssigneeSpecification : Specification<Ticket>
{
    private readonly Guid _assigneeId;
    private readonly IReadOnlyCollection<Guid> _openStatusIds;

    public OpenTicketByAssigneeSpecification(Guid assigneeId, IReadOnlyCollection<Guid> openStatusIds)
    {
        _assigneeId = assigneeId;
        _openStatusIds = openStatusIds;
    }

    public override Expression<Func<Ticket, bool>> ToExpression()
    {
        return ticket => ticket.AssignedAgentId == _assigneeId && _openStatusIds.Contains(ticket.WorkflowStatusId);
    }
}
