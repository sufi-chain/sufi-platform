using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class EfCoreBotIntakeFlowRepository
    : EfCoreRepository<IChatBotDbContext, BotIntakeFlow, Guid>, IBotIntakeFlowRepository
{
    public EfCoreBotIntakeFlowRepository(IDbContextProvider<IChatBotDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotIntakeFlow?> FindPublishedByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(flow => flow.BotDefinitionId == botDefinitionId && flow.IsPublished)
            .OrderByDescending(flow => flow.Version)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<BotIntakeFlow>> GetListByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(flow => flow.BotDefinitionId == botDefinitionId && flow.Version > 0)
            .OrderByDescending(flow => flow.Version)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> GetMaxVersionAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        var versions = await (await GetDbSetAsync())
            .Where(flow => flow.BotDefinitionId == botDefinitionId)
            .Select(flow => flow.Version)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return versions.Count == 0 ? 0 : versions.Max();
    }
}
