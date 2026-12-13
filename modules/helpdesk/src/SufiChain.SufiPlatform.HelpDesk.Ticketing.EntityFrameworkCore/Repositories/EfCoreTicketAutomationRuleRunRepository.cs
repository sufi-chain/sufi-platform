using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketAutomationRuleRunRepository :
    EfCoreRepository<ITicketingDbContext, TicketAutomationRuleRun, Guid>,
    ITicketAutomationRuleRunRepository
{
    public EfCoreTicketAutomationRuleRunRepository(IDbContextProvider<ITicketingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TicketAutomationRuleRun>> GetRecentByRuleAsync(
        Guid ruleId,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(run => run.RuleId == ruleId)
            .OrderByDescending(run => run.StartedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
