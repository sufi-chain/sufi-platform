using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.FileManager.MongoDB;

public static class FileManagerMongoDbContextExtensions
{
    public static void ConfigureSufiFileManager(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<FileItem>(b =>
        {
            b.CollectionName = SufiFileManagerDbProperties.DbTablePrefix + "FileItems";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                    new CreateIndexOptions { Name = "IX_FileItem_TenantId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("BlobName"),
                    new CreateIndexOptions { Name = "IX_FileItem_BlobName", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("FolderId"),
                    new CreateIndexOptions { Name = "IX_FileItem_FolderId", Background = true }));
            });
        });

        builder.Entity<FileFolder>(b =>
        {
            b.CollectionName = SufiFileManagerDbProperties.DbTablePrefix + "FileFolders";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Path"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_FileFolder_TenantId_Path",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("ParentId"),
                    new CreateIndexOptions { Name = "IX_FileFolder_ParentId", Background = true }));
            });
        });

        builder.Entity<FileStructure>(b =>
        {
            b.CollectionName = SufiFileManagerDbProperties.DbTablePrefix + "FileStructures";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Key"),
                    new CreateIndexOptions { Name = "IX_FileStructure_Key", Unique = true, Background = true }));
            });
        });
    }
}
