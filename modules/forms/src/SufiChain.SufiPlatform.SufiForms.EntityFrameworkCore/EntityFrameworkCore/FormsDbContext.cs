using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;

[ConnectionStringName(SufiFormsDbProperties.ConnectionStringName)]
public class FormsDbContext : AbpDbContext<FormsDbContext>, IFormsDbContext
{
    public DbSet<FormDefinition> FormDefinitions { get; set; } = null!;
    public DbSet<FormRecord> FormRecords { get; set; } = null!;
    public DbSet<FormRecordIndex> FormRecordIndexes { get; set; } = null!;
    public DbSet<FormDataJob> FormDataJobs { get; set; } = null!;

    public FormsDbContext(DbContextOptions<FormsDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureSufiForms();
    }
}
