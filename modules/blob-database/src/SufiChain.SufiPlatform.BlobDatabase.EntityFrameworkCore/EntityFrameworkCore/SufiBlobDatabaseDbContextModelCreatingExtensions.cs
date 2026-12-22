using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.BlobDatabase;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore;

public static class SufiBlobDatabaseDbContextModelCreatingExtensions
{
    public static void ConfigureSufiBlobDatabase(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<DatabaseBlobContainer>(b =>
        {
            b.ToTable(
                SufiBlobDatabaseDbProperties.DbTablePrefix + "BlobContainers",
                SufiBlobDatabaseDbProperties.DbSchema);

            b.ConfigureByConvention();
            b.Property(p => p.Name).IsRequired().HasMaxLength(DatabaseContainerConsts.MaxNameLength);
            b.HasMany<DatabaseBlob>().WithOne().HasForeignKey(p => p.ContainerId);
            b.HasIndex(x => x.Name)
                .IsUnique()
                .HasDatabaseName("IX_SufiBlobDatabase_BlobContainers_Host_Name")
                .HasFilter("[TenantId] IS NULL");
            b.HasIndex(x => new { x.TenantId, x.Name })
                .IsUnique()
                .HasDatabaseName("IX_SufiBlobDatabase_BlobContainers_TenantId_Name")
                .HasFilter("[TenantId] IS NOT NULL");
            b.ApplyObjectExtensionMappings();
        });

        builder.Entity<DatabaseBlob>(b =>
        {
            b.ToTable(
                SufiBlobDatabaseDbProperties.DbTablePrefix + "Blobs",
                SufiBlobDatabaseDbProperties.DbSchema);

            b.ConfigureByConvention();
            b.Property(p => p.ContainerId).IsRequired();
            b.Property(p => p.Name).IsRequired().HasMaxLength(DatabaseBlobConsts.MaxNameLength);
            b.Property(p => p.Content).HasMaxLength(DatabaseBlobConsts.MaxContentLength);
            b.HasOne<DatabaseBlobContainer>().WithMany().HasForeignKey(p => p.ContainerId);
            b.HasIndex(x => new { x.ContainerId, x.Name })
                .IsUnique()
                .HasDatabaseName("IX_SufiBlobDatabase_Blobs_Host_ContainerId_Name")
                .HasFilter("[TenantId] IS NULL");
            b.HasIndex(x => new { x.TenantId, x.ContainerId, x.Name })
                .IsUnique()
                .HasDatabaseName("IX_SufiBlobDatabase_Blobs_TenantId_ContainerId_Name")
                .HasFilter("[TenantId] IS NOT NULL");
            b.ApplyObjectExtensionMappings();
        });

        builder.TryConfigureObjectExtensions<SufiBlobDatabaseDbContext>();
    }
}
