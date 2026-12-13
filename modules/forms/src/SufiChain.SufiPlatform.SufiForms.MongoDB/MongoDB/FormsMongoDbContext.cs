using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

[ConnectionStringName(SufiFormsDbProperties.ConnectionStringName)]
public class FormsMongoDbContext : AbpMongoDbContext, IFormsMongoDbContext
{
    public IMongoCollection<FormDefinition> FormDefinitions => Collection<FormDefinition>();
    public IMongoCollection<FormRecord> FormRecords => Collection<FormRecord>();

    /// <inheritdoc />
    public IMongoCollection<FormRecordIndex> FormRecordIndexes => Collection<FormRecordIndex>();
    public IMongoCollection<FormDataJob> FormDataJobs => Collection<FormDataJob>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureSufiForms();
    }
}
