using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class MongoChatQuestionCardRepository
    : MongoDbRepository<ChatMongoDbContext, ChatQuestionCard, Guid>, IChatQuestionCardRepository
{
    public MongoChatQuestionCardRepository(IMongoDbContextProvider<ChatMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ChatQuestionCard?> FindByMessageIdAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(card => card.MessageId == messageId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ChatQuestionCard>> GetListBySessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(card => card.SessionId == sessionId)
            .OrderBy(card => card.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
