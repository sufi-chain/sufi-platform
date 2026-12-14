using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public interface IChatQuestionCardRepository : IRepository<ChatQuestionCard, Guid>
{
    Task<ChatQuestionCard?> FindByMessageIdAsync(Guid messageId, CancellationToken cancellationToken = default);

    Task<List<ChatQuestionCard>> GetListBySessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
}
