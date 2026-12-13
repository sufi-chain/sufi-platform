using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class EfCoreBotChannelBindingRepository
    : EfCoreRepository<IChatBotDbContext, BotChannelBinding, Guid>, IBotChannelBindingRepository
{
    public EfCoreBotChannelBindingRepository(IDbContextProvider<IChatBotDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotChannelBinding?> FindByBindingKeyAsync(string bindingKey, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(binding => binding.BindingKey == bindingKey, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<BotChannelBinding?> FindByExternalBotIdAsync(string externalBotId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(binding => binding.ExternalBotId == externalBotId, GetCancellationToken(cancellationToken));
    }
}
