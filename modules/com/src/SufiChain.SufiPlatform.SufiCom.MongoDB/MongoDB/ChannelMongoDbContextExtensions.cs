using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB;

public static class ChannelMongoDbContextExtensions
{
    public static void ConfigureBusinessChannels(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Channel>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "Channels";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("Name"),
                        new CreateIndexOptions { Name = "IX_Channel_Tenant_Name", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("Connectors.ConnectorType")
                            .Ascending("Connectors.ExternalAccountKey"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_Channel_Tenant_ConnectorAccount",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });

        builder.Entity<OperatorQueue>(b =>
        {
            b.CollectionName = SufiComDbProperties.DbTablePrefix + "OperatorQueues";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("Name"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_OperatorQueue_Tenant_Name",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });
    }
}
