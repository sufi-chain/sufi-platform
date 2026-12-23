using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;

public static class ChannelModelCreatingExtensions
{
    public static void ConfigureBusinessChannels(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ChannelConnector>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "ChannelConnectors", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.ChannelId).IsRequired();
            b.Property(x => x.ConnectorType).IsRequired();
            b.Property(x => x.ExternalAccountKey).IsRequired().HasMaxLength(ChannelConsts.MaxExternalAccountKeyLength);
            b.HasIndex(x => new { x.TenantId, x.ConnectorType, x.ExternalAccountKey }).IsUnique();
            b.HasIndex(x => x.ChannelId);
        });

        builder.Entity<Channel>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "Channels", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Name).IsRequired().HasMaxLength(ChannelConsts.MaxNameLength);
            b.Property(x => x.DisplayName).HasMaxLength(ChannelConsts.MaxDisplayNameLength);
            b.Property(x => x.Signature).HasMaxLength(ChannelConsts.MaxSignatureLength);
            b.Property(x => x.IsEnabled).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Name });
            b.HasIndex(x => new { x.TenantId, x.IsEnabled });
            b.HasMany(x => x.Connectors).WithOne().HasForeignKey(x => x.ChannelId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Connectors).AutoInclude();
        });

        builder.Entity<OperatorQueue>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "OperatorQueues", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Name).IsRequired().HasMaxLength(ChannelConsts.MaxNameLength);
            b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        });
    }
}
