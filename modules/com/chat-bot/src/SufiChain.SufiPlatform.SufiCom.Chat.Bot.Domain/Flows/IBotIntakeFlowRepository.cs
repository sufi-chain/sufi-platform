using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public interface IBotIntakeFlowRepository : IRepository<BotIntakeFlow, Guid>
{
    Task<BotIntakeFlow?> FindPublishedByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default);

    Task<List<BotIntakeFlow>> GetListByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default);

    Task<int> GetMaxVersionAsync(Guid botDefinitionId, CancellationToken cancellationToken = default);
}
