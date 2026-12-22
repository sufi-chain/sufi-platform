using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.FileManager.FileFolders;

/// <summary>
/// Represents a folder in the file manager hierarchy.
/// Can be a real custom folder or a virtual system folder.
/// </summary>
public class FileFolder : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    /// <summary>
    /// Tenant ID for multi-tenancy support
    /// </summary>
    public Guid? TenantId { get; protected set; }

    /// <summary>
    /// Display name of the folder
    /// </summary>
    public string Name { get; protected set; } = default!;

    /// <summary>
    /// Full path in the folder hierarchy (e.g., "tenant-guid/custom/my-folder/subfolder")
    /// </summary>
    public string Path { get; protected set; } = default!;

    /// <summary>
    /// Parent folder ID (null for root folders)
    /// </summary>
    public Guid? ParentId { get; protected set; }

    /// <summary>
    /// Type of folder (System, Structure, Custom)
    /// </summary>
    public FolderType Type { get; protected set; }

    /// <summary>
    /// Associated FileStructure key for Structure folders
    /// </summary>
    public string? StructureKey { get; protected set; }

    /// <summary>
    /// Icon identifier for UI display
    /// </summary>
    public string? Icon { get; protected set; }

    /// <summary>
    /// Color code for UI display (hex or named color)
    /// </summary>
    public string? Color { get; protected set; }

    /// <summary>
    /// Sort order within parent folder
    /// </summary>
    public int SortOrder { get; protected set; }

    /// <summary>
    /// Whether the folder is shared with other tenants
    /// </summary>
    public bool IsShared { get; protected set; }

    /// <summary>
    /// JSON array of tenant IDs this folder is shared with
    /// </summary>
    public string? SharedWithTenants { get; protected set; }

    /// <summary>
    /// Optional description of the folder
    /// </summary>
    public string? Description { get; protected set; }

    /// <summary>
    /// Navigation property for parent folder
    /// </summary>
    public virtual FileFolder? Parent { get; protected set; }

    /// <summary>
    /// Navigation property for child folders
    /// </summary>
    public virtual ICollection<FileFolder> Children { get; protected set; } = new List<FileFolder>();

    /// <summary>
    /// Navigation property for folder permissions
    /// </summary>
    public virtual ICollection<FolderPermission> Permissions { get; protected set; } = new List<FolderPermission>();

    protected FileFolder()
    {
    }

    public FileFolder(
        Guid id,
        Guid? tenantId,
        string name,
        string path,
        FolderType type,
        Guid? parentId = null,
        string? structureKey = null) : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name));
        Path = Check.NotNullOrWhiteSpace(path, nameof(path));
        Type = type;
        ParentId = parentId;
        StructureKey = structureKey;
        SortOrder = 0;
        IsShared = false;
    }

    /// <summary>
    /// Set folder display properties
    /// </summary>
    public void SetDisplayProperties(string? icon, string? color, string? description = null)
    {
        Icon = icon;
        Color = color;
        Description = description;
    }

    /// <summary>
    /// Update folder name and path
    /// </summary>
    public void Rename(string newName, string newPath)
    {
        Name = Check.NotNullOrWhiteSpace(newName, nameof(newName));
        Path = Check.NotNullOrWhiteSpace(newPath, nameof(newPath));
    }

    /// <summary>
    /// Move folder to new parent
    /// </summary>
    public void MoveTo(Guid? newParentId, string newPath)
    {
        ParentId = newParentId;
        Path = Check.NotNullOrWhiteSpace(newPath, nameof(newPath));
    }

    /// <summary>
    /// Replace the stored path after a parent rename or move.
    /// </summary>
    public void SetPath(string path)
    {
        Path = Check.NotNullOrWhiteSpace(path, nameof(path));
    }

    /// <summary>
    /// Bind the folder to a file-structure key.
    /// </summary>
    public void SetStructureKey(string? structureKey)
    {
        StructureKey = structureKey;
    }

    /// <summary>
    /// Convert an existing folder into a structure root.
    /// </summary>
    public void ConvertToStructureRoot(string name, string structureKey)
    {
        Type = FolderType.Structure;
        StructureKey = Check.NotNullOrWhiteSpace(structureKey, nameof(structureKey));
        Name = Check.NotNullOrWhiteSpace(name, nameof(name));
        ParentId = null;
    }

    /// <summary>
    /// Mark the folder as a custom folder.
    /// </summary>
    public void MarkAsCustom()
    {
        Type = FolderType.Custom;
    }

    /// <summary>
    /// Share folder with a tenant
    /// </summary>
    public void ShareWith(List<Guid> tenantIds)
    {
        IsShared = tenantIds.Count > 0;
        SharedWithTenants = tenantIds.Count > 0
            ? System.Text.Json.JsonSerializer.Serialize(tenantIds)
            : null;
    }

    /// <summary>
    /// Get list of tenant IDs this folder is shared with
    /// </summary>
    public List<Guid> GetSharedTenantIds()
    {
        if (string.IsNullOrEmpty(SharedWithTenants))
        {
            return new List<Guid>();
        }

        return System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(SharedWithTenants)
            ?? new List<Guid>();
    }

    /// <summary>
    /// Set the sort order for this folder
    /// </summary>
    public void SetSortOrder(int sortOrder)
    {
        SortOrder = sortOrder;
    }

    /// <summary>
    /// Replaces all folder permissions with the given set.
    /// Permissions are mutated through the aggregate root to enforce invariants.
    /// </summary>
    public void SetPermissions(IEnumerable<FolderPermission> permissions)
    {
        Permissions.Clear();
        foreach (var permission in permissions)
        {
            Permissions.Add(permission);
        }
    }

    /// <summary>
    /// Adds a single permission to the folder.
    /// </summary>
    public void AddPermission(FolderPermission permission)
    {
        Permissions.Add(permission);
    }

    /// <summary>
    /// Removes all permissions from the folder.
    /// </summary>
    public void ClearPermissions()
    {
        Permissions.Clear();
    }
}
