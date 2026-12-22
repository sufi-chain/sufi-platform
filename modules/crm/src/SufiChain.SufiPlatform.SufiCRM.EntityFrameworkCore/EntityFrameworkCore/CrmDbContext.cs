using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;

[ReplaceDbContext(typeof(IContactsDbContext))]
[ConnectionStringName(SufiCRMDbProperties.ConnectionStringName)]
public class CrmDbContext : AbpDbContext<CrmDbContext>, ICrmDbContext, IContactsDbContext
{
    public DbSet<Contact> Contacts { get; set; } = null!;
    public DbSet<Company> Companies { get; set; } = null!;
    public DbSet<ContactCompanyLink> ContactCompanyLinks { get; set; } = null!;
    public DbSet<Pipeline> Pipelines { get; set; } = null!;
    public DbSet<Stage> Stages { get; set; } = null!;
    public DbSet<Deal> Deals { get; set; } = null!;
    public DbSet<Activity> Activities { get; set; } = null!;

    public CrmDbContext(DbContextOptions<CrmDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureContacts();
        builder.ConfigureCrmDeals();
    }
}
