using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public interface IBotSessionStateRepository : IRepository<BotSessionState, Guid>
{
    Task<BotSessionState?> FindByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default);

    Task<List<BotSessionState>> GetListByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default);
}
