using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketAutomationRuleRepository :
    EfCoreRepository<ITicketingDbContext, TicketAutomationRule, Guid>,
    ITicketAutomationRuleRepository
{
    public EfCoreTicketAutomationRuleRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketAutomationRule?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await (await DetailedAsync())
            .FirstOrDefaultAsync(rule => rule.Id == id, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketAutomationRule>> GetListWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await (await DetailedAsync())
            .OrderBy(rule => rule.SortOrder)
            .ThenBy(rule => rule.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketAutomationRule>> GetEnabledAsync(
        Guid? projectId,
        TicketAutomationTriggerKind trigger,
        CancellationToken cancellationToken = default)
    {
        return await (await DetailedAsync())
            .Where(rule => rule.IsEnabled && rule.Trigger == trigger && (rule.ProjectId == null || rule.ProjectId == projectId))
            .OrderBy(rule => rule.SortOrder)
            .ThenBy(rule => rule.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketAutomationRule>> GetEnabledScheduledAsync(CancellationToken cancellationToken = default)
    {
        return await (await DetailedAsync())
            .Where(rule => rule.IsEnabled && rule.Trigger == TicketAutomationTriggerKind.Scheduled)
            .OrderBy(rule => rule.SortOrder)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<TicketAutomationRule>> DetailedAsync() =>
        (await GetQueryableAsync()).Include(rule => rule.Conditions).Include(rule => rule.Actions);
}
