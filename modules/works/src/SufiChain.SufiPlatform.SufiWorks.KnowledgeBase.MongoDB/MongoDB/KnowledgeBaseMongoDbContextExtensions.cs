using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.MongoDB;

public static class KnowledgeBaseMongoDbContextExtensions
{
    public static void ConfigureKnowledgeBase(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<KBArticle>(b =>
        {
            b.CollectionName = HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "Articles";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("ProjectId")
                            .Ascending("Status")
                            .Ascending("Visibility"),
                        new CreateIndexOptions { Name = "IX_KBArticle_Project_Status_Visibility", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("ProjectId")
                            .Ascending("IsIndexed"),
                        new CreateIndexOptions { Name = "IX_KBArticle_Project_IsIndexed", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("CategoryId"),
                        new CreateIndexOptions { Name = "IX_KBArticle_CategoryId", Background = true }));
            });
        });

        builder.Entity<KBArticleTranslation>(b =>
        {
            b.CollectionName = HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "ArticleTranslations";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("ArticleId")
                            .Ascending("LanguageCode"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_KBArticleTranslation_Article_Language",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("LanguageCode")
                            .Ascending("Slug"),
                        new CreateIndexOptions { Name = "IX_KBArticleTranslation_Language_Slug", Background = true }));
            });
        });

        builder.Entity<KBArticleVersion>(b =>
        {
            b.CollectionName = HelpDeskKnowledgeBaseDbProperties.DbTablePrefix + "ArticleVersions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("ArticleId")
                            .Ascending("LanguageCode")
                            .Ascending("VersionNumber"),
                        new CreateIndexOptions { Name = "IX_KBArticleVersion_Article_Language_Version", Background = true, Unique = true }));
            });
        });
    }
}
