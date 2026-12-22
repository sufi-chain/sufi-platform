using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;

[ConnectionStringName(SufiCRMDbProperties.ConnectionStringName)]
public interface ICrmDbContext : IEfCoreDbContext
{
    DbSet<Contact> Contacts { get; }
    DbSet<Company> Companies { get; }
    DbSet<ContactCompanyLink> ContactCompanyLinks { get; }
    DbSet<Pipeline> Pipelines { get; }
    DbSet<Stage> Stages { get; }
    DbSet<Deal> Deals { get; }
    DbSet<Activity> Activities { get; }
}
