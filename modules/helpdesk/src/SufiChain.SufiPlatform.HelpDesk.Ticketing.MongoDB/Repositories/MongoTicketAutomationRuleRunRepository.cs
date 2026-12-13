using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketAutomationRuleRunRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketAutomationRuleRun, Guid>,
    ITicketAutomationRuleRunRepository
{
    public MongoTicketAutomationRuleRunRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<TicketAutomationRuleRun>> GetRecentByRuleAsync(
        Guid ruleId,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(run => run.RuleId == ruleId)
            .OrderByDescending(run => run.StartedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
