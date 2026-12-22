using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCRM.MongoDB;

[ConnectionStringName(SufiCRMDbProperties.ConnectionStringName)]
public interface ICrmMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Contact> Contacts { get; }
    IMongoCollection<Company> Companies { get; }
    IMongoCollection<ContactCompanyLink> ContactCompanyLinks { get; }
    IMongoCollection<Pipeline> Pipelines { get; }
    IMongoCollection<Stage> Stages { get; }
    IMongoCollection<Deal> Deals { get; }
    IMongoCollection<Activity> Activities { get; }
}
