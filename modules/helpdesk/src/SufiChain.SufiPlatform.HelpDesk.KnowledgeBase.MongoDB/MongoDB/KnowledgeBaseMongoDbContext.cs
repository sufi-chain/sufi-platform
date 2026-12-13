using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.MongoDB;

[ConnectionStringName(HelpDeskKnowledgeBaseDbProperties.ConnectionStringName)]
public class KnowledgeBaseMongoDbContext : AbpMongoDbContext, IKnowledgeBaseMongoDbContext
{
    public IMongoCollection<KBArticle> Articles => Collection<KBArticle>();
    public IMongoCollection<KBArticleTranslation> ArticleTranslations => Collection<KBArticleTranslation>();
    public IMongoCollection<KBArticleVersion> ArticleVersions => Collection<KBArticleVersion>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureKnowledgeBase();
    }
}
