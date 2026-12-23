using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Repositories;

public class EfCoreBotSessionStateRepository
    : EfCoreRepository<IChatBotDbContext, BotSessionState, Guid>, IBotSessionStateRepository
{
    public EfCoreBotSessionStateRepository(IDbContextProvider<IChatBotDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<BotSessionState?> FindByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(session => session.ChatSessionId == chatSessionId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<BotSessionState>> GetListByBotAsync(Guid botDefinitionId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(session => session.BotDefinitionId == botDefinitionId)
            .OrderByDescending(session => session.CreationTime)
            .Take(ChatBotConsts.MaxSessionListCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
