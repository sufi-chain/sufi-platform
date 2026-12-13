using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Search;

public interface IKBSearchIndexUpdater
{
    Task UpsertAsync(KBSearchIndexArticleDto article, CancellationToken cancellationToken = default);

    Task RemoveAsync(KBSearchIndexArticleDto article, CancellationToken cancellationToken = default);

    Task ReindexAsync(KBSearchInput input, CancellationToken cancellationToken = default);
}
