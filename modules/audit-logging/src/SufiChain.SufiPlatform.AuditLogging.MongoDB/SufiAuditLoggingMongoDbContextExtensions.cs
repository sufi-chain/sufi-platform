using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp.MongoDB;
using Volo.Abp;

namespace SufiChain.SufiPlatform.AuditLogging.MongoDB;

public static class SufiAuditLoggingMongoDbContextExtensions
{
    public static void ConfigureAuditLogging(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<AuditLog>(b =>
        {
            b.CollectionName = SufiAuditLoggingDbProperties.DbTablePrefix + "AuditLogs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ExecutionTime"),
                    new CreateIndexOptions { Name = "IX_AuditLog_TenantId_ExecutionTime", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("UserId").Ascending("ExecutionTime"),
                    new CreateIndexOptions { Name = "IX_AuditLog_TenantId_UserId_ExecutionTime", Background = true }));
            });
        });

        builder.Entity<AuditLogExcelFile>(b =>
        {
            b.CollectionName = SufiAuditLoggingDbProperties.DbTablePrefix + "AuditLogExcelFiles";
        });
    }
}
