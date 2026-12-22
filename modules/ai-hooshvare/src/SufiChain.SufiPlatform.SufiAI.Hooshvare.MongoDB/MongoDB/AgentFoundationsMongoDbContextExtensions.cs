using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;

public static class AgentFoundationsMongoDbContextExtensions
{
    public static void ConfigureAgentFoundations(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<AgentRun>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentRuns";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("RequestIdempotencyKey"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_AgentRun_Tenant_RequestIdempotencyKey",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                                Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                                new BsonDocument("RequestIdempotencyKey", new BsonDocument("$type", "string")))
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("Status"),
                        new CreateIndexOptions { Name = "IX_AgentRun_Tenant_Status", Background = true }));
            });
        });

        builder.Entity<AgentToolApprovalRule>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentToolApprovalRules";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("IsHostMinimum"),
                        new CreateIndexOptions { Name = "IX_AgentToolApprovalRule_Tenant_HostMinimum", Background = true }));
            });
        });

        builder.Entity<AgentToolGovernanceSettings>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentToolGovernanceSettings";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_AgentToolGovernanceSettings_Tenant", Background = true }));
            });
        });

        builder.Entity<AgentHooshvareAddition>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentHooshvareAdditions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("AgentKey")
                            .Ascending("HooshvareKey"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_AgentHooshvareAddition_Tenant_Agent_Hooshvare",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });

        builder.Entity<AgentSemanticFactRecord>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentSemanticFacts");
        builder.Entity<AgentEpisodicMemoryRecord>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentEpisodicMemory");
        builder.Entity<AgentRunSharedMemoryRecord>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentRunSharedMemory";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("RunId")
                            .Ascending("MemoryKey"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_AgentRunSharedMemory_Tenant_Run_Key",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });
        builder.Entity<AgentWorkingMemoryRecord>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentWorkingMemory");
        builder.Entity<AgentMemoryPolicyRecord>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentMemoryPolicies";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_AgentMemoryPolicy_Tenant",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });
        builder.Entity<AgentMemoryErasureRecord>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "AgentMemoryErasures");
        builder.Entity<ChatAgentProfile>(b =>
        {
            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "ChatAgentProfiles";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("OwnerUserId")
                            .Ascending("Key"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_ChatAgentProfile_Tenant_Owner_Key",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });
        builder.Entity<ChatAgentSkill>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "ChatAgentSkills");
        builder.Entity<ChatAgentRoutine>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "ChatAgentRoutines");
        builder.Entity<ChatAgentDeskBinding>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "ChatAgentDeskBindings");
        builder.Entity<ChatAgentCalendarLink>(b => b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "ChatAgentCalendarLinks");
    }
}
