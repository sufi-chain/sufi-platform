using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;

public static class FileManagerDbContextModelCreatingExtensions
{
    public static void ConfigureSufiFileManager(
        this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<FileItem>(b =>
        {
            b.ToTable(SufiFileManagerDbProperties.DbTablePrefix + "FileItems", SufiFileManagerDbProperties.DbSchema);

            b.ConfigureByConvention();

            // Indexes
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.EntityType);
            b.HasIndex(x => x.EntityId);
            b.HasIndex(x => new { x.EntityType, x.EntityId });
            b.HasIndex(x => x.StructureKey);
            b.HasIndex(x => x.SourceEntityId);
            b.HasIndex(x => x.IsArchived);
            b.HasIndex(x => x.ArchivedAt);
            b.HasIndex(x => x.BlobName);
            b.HasIndex(x => x.FileType);
            b.HasIndex(x => x.IsTemp);
            b.HasIndex(x => x.CreationTime);

            // Properties
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.OriginalName).IsRequired().HasMaxLength(512);
            b.Property(x => x.BlobName).IsRequired().HasMaxLength(1024);
            b.Property(x => x.MimeType).IsRequired().HasMaxLength(128);
            b.Property(x => x.StorageProvider);
            b.Property(x => x.ThumbnailBlobName).HasMaxLength(1024);
            b.Property(x => x.EntityType).HasMaxLength(128);
            b.Property(x => x.Alt).HasMaxLength(512);
            b.Property(x => x.StructureKey).HasMaxLength(256);
            b.Property(x => x.CustomMetadata).HasMaxLength(4000);
            b.Property(x => x.ContentHash).HasMaxLength(64);


            b.Property(x => x.Tags)
                .HasConversion(
                    v => JsonSerializer.Serialize(v ?? new List<string>(), JsonSerializerOptions.Default),
                    v => DeserializeTags(v))
                .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                    (left, right) => (left ?? new List<string>()).SequenceEqual(right ?? new List<string>()),
                    value => (value ?? new List<string>()).Aggregate(0, (hash, item) => HashCode.Combine(hash, item == null ? 0 : StringComparer.Ordinal.GetHashCode(item))),
                    value => (value ?? new List<string>()).ToList()));

            b.Property(x => x.Tags)
                .HasMaxLength(2048);

            // FolderId for custom folder reference
            b.HasIndex(x => x.FolderId);
        });

        builder.Entity<FileStructure>(b =>
        {
            b.ToTable(SufiFileManagerDbProperties.DbTablePrefix + "FileStructures", SufiFileManagerDbProperties.DbSchema);

            b.ConfigureByConvention();

            // Indexes
            b.HasIndex(x => x.Key).IsUnique();

            // Properties
            b.Property(x => x.Key).IsRequired().HasMaxLength(256);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(256);
            b.Property(x => x.Description).HasMaxLength(1024);
            b.Property(x => x.AllowedExtensions).IsRequired().HasMaxLength(512);
            b.Property(x => x.AllowedMimeTypes).IsRequired().HasMaxLength(1024);
            b.Property(x => x.StorageProvider).HasMaxLength(128);
            b.Property(x => x.BaseUrl).HasMaxLength(512);
        });

        builder.Entity<FileFolder>(b =>
        {
            b.ToTable(SufiFileManagerDbProperties.DbTablePrefix + "FileFolders", SufiFileManagerDbProperties.DbSchema);

            b.ConfigureByConvention();

            // Indexes
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ParentId);
            b.HasIndex(x => new { x.TenantId, x.Path })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.Type);
            b.HasIndex(x => x.StructureKey);
            b.HasIndex(x => x.IsShared);

            // Properties
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Path).IsRequired().HasMaxLength(1024);
            b.Property(x => x.StructureKey).HasMaxLength(256);
            b.Property(x => x.Icon).HasMaxLength(64);
            b.Property(x => x.Color).HasMaxLength(32);
            b.Property(x => x.SharedWithTenants).HasMaxLength(4000);
            b.Property(x => x.Description).HasMaxLength(1024);

            // Self-referencing relationship for parent/child
            b.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship with permissions
            b.HasMany(x => x.Permissions)
                .WithOne(x => x.Folder)
                .HasForeignKey(x => x.FolderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FolderPermission>(b =>
        {
            b.ToTable(SufiFileManagerDbProperties.DbTablePrefix + "FolderPermissions", SufiFileManagerDbProperties.DbSchema);

            b.ConfigureByConvention();

            // Match FileFolder's global filters so permissions for filtered folders are filtered too.
            b.HasQueryFilter(x => x.Folder != null);

           // Indexes
           b.HasIndex(x => x.FolderId);
           b.HasIndex(x => x.UserId);
           b.HasIndex(x => x.RoleId);
            b.HasIndex(x => x.OrganizationUnitId);
           b.HasIndex(x => new { x.FolderId, x.UserId });
           b.HasIndex(x => new { x.FolderId, x.RoleId });
            b.HasIndex(x => new { x.FolderId, x.OrganizationUnitId });
        });
    }

    private static List<string> DeserializeTags(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new List<string>();
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith('['))
        {
            try
            {
                return JsonSerializer.Deserialize<List<string>>(trimmed, JsonSerializerOptions.Default) ?? new List<string>();
            }
            catch (JsonException)
            {
                return new List<string>();
            }
        }

        return trimmed
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }
}
