using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class MongoBotIntakeFlowRepository
    : MongoDbRepository<ChatBotMongoDbContext, BotIntakeFlow, Guid>, IBotIntakeFlowRepository
{
    public MongoBotIntakeFlowRepository(IMongoDbContextProvider<ChatBotMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotIntakeFlow?> FindPublishedByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(flow => flow.BotDefinitionId == botDefinitionId && flow.IsPublished)
            .OrderByDescending(flow => flow.Version)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<BotIntakeFlow>> GetListByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(flow => flow.BotDefinitionId == botDefinitionId && flow.Version > 0)
            .OrderByDescending(flow => flow.Version)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> GetMaxVersionAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        var versions = await (await GetQueryableAsync())
            .Where(flow => flow.BotDefinitionId == botDefinitionId)
            .Select(flow => flow.Version)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return versions.Count == 0 ? 0 : versions.Max();
    }
}
