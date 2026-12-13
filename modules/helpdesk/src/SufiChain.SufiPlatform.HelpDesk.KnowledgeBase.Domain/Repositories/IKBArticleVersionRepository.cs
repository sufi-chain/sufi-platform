using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;

public interface IKBArticleVersionRepository : IRepository<KBArticleVersion, Guid>
{
    Task<List<KBArticleVersion>> GetByArticleAsync(Guid articleId, string? languageCode = null, CancellationToken cancellationToken = default);
    Task<KBArticleVersion?> FindByVersionNumberAsync(Guid articleId, int versionNumber, string? languageCode = null, CancellationToken cancellationToken = default);
}
