using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

public class MongoTicketAutomationRuleRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketAutomationRule, Guid>,
    ITicketAutomationRuleRepository
{
    public MongoTicketAutomationRuleRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<TicketAutomationRule?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await FindAsync(id, cancellationToken: GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketAutomationRule>> GetListWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .OrderBy(rule => rule.SortOrder)
            .ThenBy(rule => rule.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketAutomationRule>> GetEnabledAsync(
        Guid? projectId,
        TicketAutomationTriggerKind trigger,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(rule => rule.IsEnabled && rule.Trigger == trigger && (rule.ProjectId == null || rule.ProjectId == projectId))
            .OrderBy(rule => rule.SortOrder)
            .ThenBy(rule => rule.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<TicketAutomationRule>> GetEnabledScheduledAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(rule => rule.IsEnabled && rule.Trigger == TicketAutomationTriggerKind.Scheduled)
            .OrderBy(rule => rule.SortOrder)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
