using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Identity.MongoDB;

public static class SufiIdentityMongoDbContextExtensions
{
    public static void ConfigureIdentity(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<IdentityUser>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "Users";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("NormalizedUserName"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_IdentityUser_TenantId_NormalizedUserName",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("NormalizedEmail"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_IdentityUser_TenantId_NormalizedEmail",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("UserName"),
                    new CreateIndexOptions { Name = "IX_IdentityUser_UserName", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Email"),
                    new CreateIndexOptions { Name = "IX_IdentityUser_Email", Background = true }));
            });
        });

        builder.Entity<IdentityRole>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "Roles";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("NormalizedName"),
                    new CreateIndexOptions
                    {
                        Name = "IX_IdentityRole_TenantId_NormalizedName",
                        Unique = true,
                        Background = true
                    }));
            });
        });

        builder.Entity<IdentityClaimType>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "ClaimTypes";
        });

        builder.Entity<OrganizationUnit>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "OrganizationUnits";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Code"),
                    new CreateIndexOptions { Name = "IX_OrganizationUnit_Code", Background = true }));
            });
        });

        builder.Entity<IdentitySecurityLog>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "SecurityLogs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("UserId"),
                    new CreateIndexOptions { Name = "IX_IdentitySecurityLog_TenantId_UserId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ApplicationName"),
                    new CreateIndexOptions { Name = "IX_IdentitySecurityLog_TenantId_ApplicationName", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Identity"),
                    new CreateIndexOptions { Name = "IX_IdentitySecurityLog_TenantId_Identity", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Action"),
                    new CreateIndexOptions { Name = "IX_IdentitySecurityLog_TenantId_Action", Background = true }));
            });
        });

        builder.Entity<IdentityLinkUser>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "LinkUsers";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("SourceUserId")
                        .Ascending("SourceTenantId")
                        .Ascending("TargetUserId")
                        .Ascending("TargetTenantId"),
                    new CreateIndexOptions { Name = "IX_IdentityLinkUser_Source_Target", Unique = true, Background = true }));
            });
        });

        builder.Entity<IdentityUserDelegation>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "UserDelegations";
        });

        builder.Entity<IdentitySession>(b =>
        {
            b.CollectionName = SufiIdentityDbProperties.DbTablePrefix + "Sessions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("SessionId"),
                    new CreateIndexOptions { Name = "IX_IdentitySession_SessionId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("Device"),
                    new CreateIndexOptions { Name = "IX_IdentitySession_Device", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("UserId"),
                    new CreateIndexOptions { Name = "IX_IdentitySession_TenantId_UserId", Background = true }));
            });
        });
    }
}
