using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;

[ConnectionStringName(SufiFormsDbProperties.ConnectionStringName)]
public interface IFormsDbContext : IEfCoreDbContext
{
    DbSet<FormDefinition> FormDefinitions { get; }
    DbSet<FormRecord> FormRecords { get; }
    DbSet<FormRecordIndex> FormRecordIndexes { get; }
    DbSet<FormDataJob> FormDataJobs { get; }
}
