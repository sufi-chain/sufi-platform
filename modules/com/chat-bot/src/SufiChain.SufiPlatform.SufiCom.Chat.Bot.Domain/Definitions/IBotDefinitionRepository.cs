using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public interface IBotDefinitionRepository : IRepository<BotDefinition, Guid>
{
    Task<BotDefinition?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default);
}
