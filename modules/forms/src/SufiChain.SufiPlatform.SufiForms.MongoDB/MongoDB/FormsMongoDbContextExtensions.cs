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
        });

        builder.Entity<FormRecord>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormRecords";
            // Indexes for MongoDB:
            // db.SufiForms.FormRecords.createIndex({ tenantId:1, formKey:1, creationTime:-1 })
            // db.SufiForms.FormRecords.createIndex({ tenantId:1, formKey:1, externalReference:1 })
            // db.SufiForms.FormRecords.createIndex({ tenantId:1, workflowInstanceId:1 })
            // db.SufiForms.FormRecords.createIndex({ tenantId:1, chatSessionId:1 })
            // For indexable field queries add compound indexes on values.{fieldName} paths:
            // db.SufiForms.FormRecords.createIndex({ tenantId:1, formKey:1, "values.someField":1 })
        });

        builder.Entity<FormRecordIndex>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormRecordIndexes";
            // Indexes:
            // db.SufiForms.FormRecordIndexes.createIndex({ tenantId:1, formKey:1, fieldName:1, textValue:1 })
            // db.SufiForms.FormRecordIndexes.createIndex({ tenantId:1, formKey:1, fieldName:1, numericValue:1 })
            // db.SufiForms.FormRecordIndexes.createIndex({ tenantId:1, formKey:1, fieldName:1, dateTimeValue:1 })
            // db.SufiForms.FormRecordIndexes.createIndex({ tenantId:1, formKey:1, fieldName:1, guidValue:1 })
            // db.SufiForms.FormRecordIndexes.createIndex({ formRecordId:1 })
        });

        builder.Entity<FormDataJob>(b =>
        {
            b.CollectionName = SufiFormsDbProperties.DbTablePrefix + "FormDataJobs";
            // Indexes:
            // db.SufiForms.FormDataJobs.createIndex({ tenantId:1, formDefinitionId:1, status:1 })
            // db.SufiForms.FormDataJobs.createIndex({ tenantId:1, requestedByUserId:1, creationTime:-1 })
        });
    }
}
