using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class MongoBotChannelBindingRepository
    : MongoDbRepository<ChatBotMongoDbContext, BotChannelBinding, Guid>, IBotChannelBindingRepository
{
    public MongoBotChannelBindingRepository(IMongoDbContextProvider<ChatBotMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotChannelBinding?> FindByBindingKeyAsync(string bindingKey, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(binding => binding.BindingKey == bindingKey, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<BotChannelBinding?> FindByExternalBotIdAsync(string externalBotId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(binding => binding.ExternalBotId == externalBotId, GetCancellationToken(cancellationToken));
    }
}
