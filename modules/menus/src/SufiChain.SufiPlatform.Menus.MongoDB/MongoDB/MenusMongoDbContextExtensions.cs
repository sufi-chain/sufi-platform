using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.Menus.Menus;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Menus.MongoDB;

public static class MenusMongoDbContextExtensions
{
    public static void ConfigureSufiMenus(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Menu>(b =>
        {
            b.CollectionName = SufiMenusDbProperties.DbTablePrefix + "Menus";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("ContextType")
                        .Ascending("ContextId")
                        .Ascending("Name"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Menu_TenantId_ContextType_ContextId_Name",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("IsActive").Ascending("DisplayName"),
                    new CreateIndexOptions { Name = "IX_Menu_TenantId_IsActive_DisplayName", Background = true }));
            });
        });

        builder.Entity<MenuItem>(b =>
        {
            b.CollectionName = SufiMenusDbProperties.DbTablePrefix + "MenuItems";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("MenuId").Ascending("Slug"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_MenuItem_TenantId_MenuId_Slug",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("MenuId").Ascending("ParentId").Ascending("DisplayOrder"),
                    new CreateIndexOptions { Name = "IX_MenuItem_MenuId_ParentId_DisplayOrder", Background = true }));
            });
        });
    }
}
