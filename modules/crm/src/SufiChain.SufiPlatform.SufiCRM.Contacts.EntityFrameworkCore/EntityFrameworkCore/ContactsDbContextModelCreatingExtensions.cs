using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;

public static class ContactsDbContextModelCreatingExtensions
{
    public static void ConfigureContacts(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Contact>(b =>
        {
            b.ToTable(SufiCRMContactsDbProperties.DbTablePrefix + "Contacts", SufiCRMContactsDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(ContactsConsts.MaxDisplayNameLength);
            b.Property(x => x.FirstName).HasMaxLength(ContactsConsts.MaxFirstNameLength);
            b.Property(x => x.Surname).HasMaxLength(ContactsConsts.MaxSurnameLength);
            b.Property(x => x.Email).HasMaxLength(ContactsConsts.MaxEmailLength);
            b.Property(x => x.PhoneNumber).HasMaxLength(ContactsConsts.MaxPhoneNumberLength);
            b.Property(x => x.TelegramUserId).HasMaxLength(ContactsConsts.MaxTelegramUserIdLength);
            b.Property(x => x.LocationLabel).HasMaxLength(ContactsConsts.MaxLocationLabelLength);
            b.Property(x => x.InvitationToken).HasMaxLength(ContactsConsts.MaxInvitationTokenLength);
            b.Property(x => x.InvitationShortUrl).HasMaxLength(ContactsConsts.MaxShortUrlLength);

            b.HasIndex(x => new { x.TenantId, x.UserIdentityId });
            b.HasIndex(x => new { x.TenantId, x.Email });
            b.HasIndex(x => new { x.TenantId, x.TelegramUserId })
                
                .IsUniqueWhere(builder, SufiIndexRule.IsNotNull("TelegramUserId"), SufiIndexRule.ActiveRows);
            b.HasIndex(x => x.InvitationToken);
        });
    }
}
