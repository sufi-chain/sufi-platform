using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.MongoDB;

public static class HelpDeskMongoDbContextExtensions
{
    public static void ConfigureHelpDesk(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<HelpDeskProject>(b =>
        {
            b.CollectionName = SufiHelpDeskDbProperties.DbTablePrefix + "Projects";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Slug"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_HelpDeskProject_Tenant_Slug",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Key"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_HelpDeskProject_Tenant_Key",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Type("Key", BsonType.String),
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false))
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("IsActive"), new CreateIndexOptions { Name = "IX_HelpDeskProject_IsActive", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Name"), new CreateIndexOptions { Name = "IX_HelpDeskProject_Tenant_Name", Background = true }));
            });
        });

        builder.Entity<ProjectAiWorkspaceAssignment>(b =>
        {
            b.CollectionName = SufiHelpDeskDbProperties.DbTablePrefix + "ProjectAiWorkspaceAssignments";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("Purpose"), new CreateIndexOptions { Name = "IX_ProjectAiWorkspaceAssignment_Tenant_Project_Purpose", Background = true, Unique = true }));
            });
        });

        builder.Entity<HelpDeskProjectAccessGrant>(b =>
        {
            b.CollectionName = SufiHelpDeskDbProperties.DbTablePrefix + "ProjectAccessGrants";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("PrincipalKind").Ascending("PrincipalId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_ProjectAccessGrant_Tenant_Project_Principal",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("PrincipalKind").Ascending("PrincipalId"),
                    new CreateIndexOptions { Name = "IX_ProjectAccessGrant_Tenant_Principal", Background = true }));
            });
        });
    }
}
