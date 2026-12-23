using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class MongoBotSessionStateRepository
    : MongoDbRepository<ChatBotMongoDbContext, BotSessionState, Guid>, IBotSessionStateRepository
{
    public MongoBotSessionStateRepository(IMongoDbContextProvider<ChatBotMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotSessionState?> FindByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(session => session.ChatSessionId == chatSessionId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<BotSessionState>> GetListByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(session => session.BotDefinitionId == botDefinitionId)
            .OrderByDescending(session => session.CreationTime)
            .Take(ChatBotConsts.MaxSessionListCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
