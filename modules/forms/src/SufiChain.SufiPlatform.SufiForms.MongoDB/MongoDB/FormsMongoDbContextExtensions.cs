using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

public static class FormsMongoDbContextExtensions
{
    public static void ConfigureSufiForms(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<FormDefinition>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormDefinitions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Key"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_FormDefinition_TenantId_Key",
                        Unique = true,
                        Background = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("PublishState").Ascending("IsActive"),
                    new CreateIndexOptions { Name = "IX_FormDefinition_TenantId_PublishState_IsActive", Background = true }));
            });
        });

        builder.Entity<FormRecord>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormRecords";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("FormKey").Descending("CreationTime"),
                    new CreateIndexOptions { Name = "IX_FormRecord_TenantId_FormKey_CreationTime", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("FormKey").Ascending("ExternalReference"),
                    new CreateIndexOptions { Name = "IX_FormRecord_TenantId_FormKey_ExternalReference", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("WorkflowInstanceId"),
                    new CreateIndexOptions { Name = "IX_FormRecord_TenantId_WorkflowInstanceId", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ChatSessionId"),
                    new CreateIndexOptions { Name = "IX_FormRecord_TenantId_ChatSessionId", Background = true }));
            });
        });

        builder.Entity<FormRecordIndex>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormRecordIndexes";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("FormKey")
                        .Ascending("FieldName")
                        .Ascending("TextValue"),
                    new CreateIndexOptions { Name = "IX_FormRecordIndex_TenantId_FormKey_FieldName_TextValue", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("FormKey")
                        .Ascending("FieldName")
                        .Ascending("NumericValue"),
                    new CreateIndexOptions { Name = "IX_FormRecordIndex_TenantId_FormKey_FieldName_NumericValue", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("FormKey")
                        .Ascending("FieldName")
                        .Ascending("DateTimeValue"),
                    new CreateIndexOptions { Name = "IX_FormRecordIndex_TenantId_FormKey_FieldName_DateTimeValue", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("FormKey")
                        .Ascending("FieldName")
                        .Ascending("GuidValue"),
                    new CreateIndexOptions { Name = "IX_FormRecordIndex_TenantId_FormKey_FieldName_GuidValue", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("FormRecordId"),
                    new CreateIndexOptions { Name = "IX_FormRecordIndex_FormRecordId", Background = true }));
            });
        });

        builder.Entity<FormDataJob>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormDataJobs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("FormDefinitionId").Ascending("Status"),
                    new CreateIndexOptions { Name = "IX_FormDataJob_TenantId_FormDefinitionId_Status", Background = true }));

                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("RequestedByUserId").Descending("CreationTime"),
                    new CreateIndexOptions { Name = "IX_FormDataJob_TenantId_RequestedByUserId_CreationTime", Background = true }));
            });
        });
    }
}
