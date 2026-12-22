using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Permissions.MongoDB;

public static class SufiPermissionsMongoDbContextExtensions
{
    public static void ConfigurePermissions(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<PermissionGroupDefinitionRecord>(b =>
        {
            b.CollectionName = SufiPermissionsDbProperties.DbTablePrefix + "PermissionGroups";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_PermissionGroup_Name", Unique = true, Background = true }));
            });
        });

        builder.Entity<PermissionDefinitionRecord>(b =>
        {
            b.CollectionName = SufiPermissionsDbProperties.DbTablePrefix + "Permissions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ResourceName").Ascending("Name"),
                    new CreateIndexOptions { Name = "IX_Permission_ResourceName_Name", Unique = true, Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("GroupName"),
                    new CreateIndexOptions { Name = "IX_Permission_GroupName", Background = true }));
            });
        });

        builder.Entity<PermissionGrant>(b =>
        {
            b.CollectionName = SufiPermissionsDbProperties.DbTablePrefix + "PermissionGrants";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("Name")
                        .Ascending("ProviderName")
                        .Ascending("ProviderKey"),
                    new CreateIndexOptions { Name = "IX_PermissionGrant_Tenant_Name_Provider", Unique = true, Background = true }));
            });
        });

        builder.Entity<ResourcePermissionGrant>(b =>
        {
            b.CollectionName = SufiPermissionsDbProperties.DbTablePrefix + "ResourcePermissionGrants";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("Name")
                        .Ascending("ResourceName")
                        .Ascending("ResourceKey")
                        .Ascending("ProviderName")
                        .Ascending("ProviderKey"),
                    new CreateIndexOptions { Name = "IX_ResourcePermissionGrant_Tenant_Resource_Provider", Unique = true, Background = true }));
            });
        });
    }
}
