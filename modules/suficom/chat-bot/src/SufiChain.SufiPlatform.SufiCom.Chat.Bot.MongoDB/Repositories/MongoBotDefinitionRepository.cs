using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class MongoBotDefinitionRepository
    : MongoDbRepository<ChatBotMongoDbContext, BotDefinition, Guid>, IBotDefinitionRepository
{
    public MongoBotDefinitionRepository(IMongoDbContextProvider<ChatBotMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotDefinition?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = BotDefinition.NormalizeSlug(slug);
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(bot => bot.Slug == normalized, GetCancellationToken(cancellationToken));
    }
}
