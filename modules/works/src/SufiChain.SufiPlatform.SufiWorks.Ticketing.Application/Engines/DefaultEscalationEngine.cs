using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// MVP tier-1 escalation. On breach/at-risk it reassigns within the same team via
/// <see cref="IAssignmentService"/> (least-load), preferring an agent different from the
/// current one. Priority bump and tier-2 (refer up OU hierarchy) are deferred to Phase 18.
/// Replaces <c>NullEscalationEngine</c>.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IEscalationEngine))]
public class DefaultEscalationEngine : IEscalationEngine, ITransientDependency
{
    private readonly IAssignmentService _assignmentService;
    private readonly ITicketRepository _ticketRepository;
    private readonly ITicketWorkflowRepository _workflows;

    public DefaultEscalationEngine(
        IAssignmentService assignmentService,
        ITicketRepository ticketRepository,
        ITicketWorkflowRepository workflows)
    {
        _assignmentService = assignmentService;
        _ticketRepository = ticketRepository;
        _workflows = workflows;
    }

    public virtual async Task<EscalationResult> HandleAsync(EscalationContext context, CancellationToken cancellationToken = default)
    {
        if (context.Tier != 1 || context.OrganizationUnitId == null)
        {
            return new EscalationResult { Reason = "No team to escalate within" };
        }

        var ticket = await _ticketRepository.FindAsync(context.TicketId, cancellationToken: cancellationToken);
        if (ticket == null || !await TryBindStatusAsync(ticket, cancellationToken) || ticket.IsTerminal)
        {
            return new EscalationResult { Reason = "Ticket is not actionable" };
        }

        var assignment = await _assignmentService.TryAssignAsync(new TicketAssignmentContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            WorkQueueId = ticket.WorkQueueId,
            Priority = ticket.Priority
        }, cancellationToken);

        if (assignment.Assigned && assignment.AgentId != null && assignment.AgentId != context.CurrentAgentId)
        {
            return new EscalationResult
            {
                Reassigned = true,
                NewAgentId = assignment.AgentId,
                Reason = "Tier-1 reassign within team"
            };
        }

        return new EscalationResult { Reason = assignment.Reason };
    }

    private async Task<bool> TryBindStatusAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        if (ticket.TryGetBoundStatus() != null)
        {
            return true;
        }

        var workflow = await _workflows.FindByStatusIdAsync(ticket.WorkflowStatusId, cancellationToken);
        if (workflow == null)
        {
            return false;
        }

        ticket.Bind(workflow);
        return true;
    }
}
