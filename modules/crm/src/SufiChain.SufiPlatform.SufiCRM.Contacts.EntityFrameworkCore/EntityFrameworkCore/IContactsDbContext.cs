using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;

[ConnectionStringName(SufiCRMContactsDbProperties.ConnectionStringName)]
public interface IContactsDbContext : IEfCoreDbContext
{
    DbSet<Contact> Contacts { get; }
}
