using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.MongoDB;

[ConnectionStringName(HelpDeskKnowledgeBaseDbProperties.ConnectionStringName)]
public interface IKnowledgeBaseMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<KBArticle> Articles { get; }
    IMongoCollection<KBArticleTranslation> ArticleTranslations { get; }
    IMongoCollection<KBArticleVersion> ArticleVersions { get; }
}
