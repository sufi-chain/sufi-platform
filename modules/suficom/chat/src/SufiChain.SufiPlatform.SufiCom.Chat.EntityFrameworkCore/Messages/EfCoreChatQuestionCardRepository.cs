using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class EfCoreChatQuestionCardRepository
    : EfCoreRepository<ISufiComChatDbContext, ChatQuestionCard, Guid>, IChatQuestionCardRepository
{
    public EfCoreChatQuestionCardRepository(IDbContextProvider<ISufiComChatDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ChatQuestionCard?> FindByMessageIdAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .FirstOrDefaultAsync(card => card.MessageId == messageId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ChatQuestionCard>> GetListBySessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(card => card.SessionId == sessionId)
            .OrderBy(card => card.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
