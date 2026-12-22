using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp.MongoDB;
using SufiChain.SufiPlatform.OpenIddict.Applications;
using SufiChain.SufiPlatform.OpenIddict.Authorizations;
using SufiChain.SufiPlatform.OpenIddict.Scopes;
using SufiChain.SufiPlatform.OpenIddict.Tokens;
using Volo.Abp;

namespace SufiChain.SufiPlatform.OpenIddict.MongoDB;

public static class OpenIddictMongoDbContextExtensions
{
    public static void ConfigureOpenIddict(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<OpenIddictApplication>(b =>
        {
            b.CollectionName = SufiOpenIddictDbProperties.DbTablePrefix + "Applications";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ClientId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_OpenIddictApplication_ClientId",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                            Builders<BsonDocument>.Filter.Type("ClientId", BsonType.String))
                    }));
            });
        });

        builder.Entity<OpenIddictAuthorization>(b =>
        {
            b.CollectionName = SufiOpenIddictDbProperties.DbTablePrefix + "Authorizations";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("ApplicationId")
                        .Ascending("Status")
                        .Ascending("Subject")
                        .Ascending("Type"),
                    new CreateIndexOptions { Name = "IX_OpenIddictAuthorization_Application_Status_Subject_Type", Background = true }));
            });
        });

        builder.Entity<OpenIddictScope>(b =>
        {
            b.CollectionName = SufiOpenIddictDbProperties.DbTablePrefix + "Scopes";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_OpenIddictScope_Name",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                            Builders<BsonDocument>.Filter.Type("Name", BsonType.String))
                    }));
            });
        });

        builder.Entity<OpenIddictToken>(b =>
        {
            b.CollectionName = SufiOpenIddictDbProperties.DbTablePrefix + "Tokens";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ReferenceId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_OpenIddictToken_ReferenceId",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Type("ReferenceId", BsonType.String)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("ApplicationId")
                        .Ascending("Status")
                        .Ascending("Subject")
                        .Ascending("Type"),
                    new CreateIndexOptions { Name = "IX_OpenIddictToken_Application_Status_Subject_Type", Background = true }));
            });
        });
    }
}
