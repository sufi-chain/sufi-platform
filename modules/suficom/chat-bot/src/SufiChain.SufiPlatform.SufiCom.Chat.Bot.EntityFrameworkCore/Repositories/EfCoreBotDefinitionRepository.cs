using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class EfCoreBotDefinitionRepository
    : EfCoreRepository<IChatBotDbContext, BotDefinition, Guid>, IBotDefinitionRepository
{
    public EfCoreBotDefinitionRepository(IDbContextProvider<IChatBotDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotDefinition?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = BotDefinition.NormalizeSlug(slug);
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(bot => bot.Slug == normalized, GetCancellationToken(cancellationToken));
    }
}
