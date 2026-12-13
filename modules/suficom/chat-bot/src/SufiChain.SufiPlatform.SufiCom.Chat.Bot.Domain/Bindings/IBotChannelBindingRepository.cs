using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

public interface IBotChannelBindingRepository : IRepository<BotChannelBinding, Guid>
{
    Task<BotChannelBinding?> FindByBindingKeyAsync(string bindingKey, CancellationToken cancellationToken = default);

    Task<BotChannelBinding?> FindByExternalBotIdAsync(string externalBotId, CancellationToken cancellationToken = default);
}
