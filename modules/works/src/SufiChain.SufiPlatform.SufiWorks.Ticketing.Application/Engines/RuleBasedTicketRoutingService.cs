using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// MVP routing service. Picks the first ordered active <see cref="RoutingRule"/> whose
/// (Project, Category) scope matches, then resolves the most specific <see cref="WorkQueue"/>
/// for that OU. Returns an unrouted result when no rule matches (ticket stays in the
/// global unassigned pool for manual claim). Replaces <c>NullRoutingService</c>.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ITicketRoutingService))]
public class RuleBasedTicketRoutingService : ITicketRoutingService, ITransientDependency
{
    private readonly IRoutingRuleRepository _ruleRepository;
    private readonly IWorkQueueRepository _workQueueRepository;

    public RuleBasedTicketRoutingService(
        IRoutingRuleRepository ruleRepository,
        IWorkQueueRepository workQueueRepository)
    {
        _ruleRepository = ruleRepository;
        _workQueueRepository = workQueueRepository;
    }

    public virtual async Task<RoutingResult> ResolveOuAsync(TicketRoutingContext context, CancellationToken cancellationToken = default)
    {
        var rules = await _ruleRepository.GetActiveOrderedAsync(context.TenantId, cancellationToken);

        var match = rules.FirstOrDefault(r => MatchesScope(r, context));
        if (match == null)
        {
            return new RoutingResult { Reason = "No routing rule matched" };
        }

        var queue = await _workQueueRepository.FindForRouteAsync(
            match.OrganizationUnitId,
            context.ProjectId,
            context.CategoryId,
            context.TenantId,
            cancellationToken);

        return new RoutingResult
        {
            OrganizationUnitId = match.OrganizationUnitId,
            WorkQueueId = queue?.Id,
            MatchedRuleId = match.Id,
            Reason = queue != null ? "Routed to team queue" : "Routed to team"
        };
    }

    protected virtual bool MatchesScope(RoutingRule rule, TicketRoutingContext context)
    {
        if (rule.ProjectId != null && rule.ProjectId != context.ProjectId)
        {
            return false;
        }

        if (rule.CategoryId != null && rule.CategoryId != context.CategoryId)
        {
            return false;
        }

        return true;
    }
}
