using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;

[ConnectionStringName(SufiCRMContactsDbProperties.ConnectionStringName)]
public class ContactsDbContext : AbpDbContext<ContactsDbContext>, IContactsDbContext
{
    public DbSet<Contact> Contacts { get; set; } = null!;

    public ContactsDbContext(DbContextOptions<ContactsDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureContacts();
    }
}
