using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB;

[ConnectionStringName(SufiCRMContactsDbProperties.ConnectionStringName)]
public interface IContactsMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<Contact> Contacts { get; }
}
