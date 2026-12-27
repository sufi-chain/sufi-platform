using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.MongoDB;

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
