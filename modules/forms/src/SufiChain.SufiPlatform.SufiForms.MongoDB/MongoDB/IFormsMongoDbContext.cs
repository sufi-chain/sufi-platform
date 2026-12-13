using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

public interface IFormsMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<FormDefinition> FormDefinitions { get; }
    IMongoCollection<FormRecord> FormRecords { get; }

    /// <summary>
    /// Index projection collection.
    /// MongoDB indexes on <c>values.{fieldName}</c> paths serve as the indexable filter mechanism
    /// instead of a separate projection table.  This collection mirrors the EF approach for
    /// providers that need a flat index document.
    /// </summary>
    IMongoCollection<FormRecordIndex> FormRecordIndexes { get; }
    IMongoCollection<FormDataJob> FormDataJobs { get; }
}
