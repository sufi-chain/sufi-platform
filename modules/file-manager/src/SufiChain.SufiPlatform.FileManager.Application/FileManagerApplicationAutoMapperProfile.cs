using System;
using System.Collections.Generic;
using System.Text.Json;
using Riok.Mapperly.Abstractions;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using Volo.Abp.Mapperly;

namespace SufiChain.SufiPlatform.FileManager;

#pragma warning disable RMG066
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
[MapExtraProperties]
public partial class FileItemToFileItemDtoMapper : MapperBase<FileItem, FileItemDto>
{
    [MapperIgnoreTarget(nameof(FileItemDto.StructureIsPublicAccess))]
    [MapperIgnoreTarget(nameof(FileItemDto.StructureBaseUrl))]
    [MapperIgnoreTarget(nameof(FileItemDto.StructureStorageProvider))]
    [MapperIgnoreTarget(nameof(FileItemDto.SourceEntityType))]
    public override partial FileItemDto Map(FileItem source);

    [MapperIgnoreTarget(nameof(FileItemDto.StructureIsPublicAccess))]
    [MapperIgnoreTarget(nameof(FileItemDto.StructureBaseUrl))]
    [MapperIgnoreTarget(nameof(FileItemDto.StructureStorageProvider))]
    [MapperIgnoreTarget(nameof(FileItemDto.SourceEntityType))]
    public override partial void Map(FileItem source, FileItemDto destination);
}
#pragma warning restore RMG066

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
[MapExtraProperties]
public partial class FileStructureToFileStructureDtoMapper : MapperBase<FileStructure, FileStructureDto>
{
    [MapperIgnoreTarget(nameof(FileStructureDto.HasDefaultConfig))]
    [MapperIgnoreTarget(nameof(FileStructureDto.IsModifiedFromDefault))]
    [MapperIgnoreTarget(nameof(FileStructureDto.IsStatic))]
    [MapperIgnoreTarget(nameof(FileStructureDto.StorageConfig))]
    [MapperIgnoreTarget(nameof(FileStructureDto.LocalizationResourceName))]
    public override partial FileStructureDto Map(FileStructure source);

    [MapperIgnoreTarget(nameof(FileStructureDto.HasDefaultConfig))]
    [MapperIgnoreTarget(nameof(FileStructureDto.IsModifiedFromDefault))]
    [MapperIgnoreTarget(nameof(FileStructureDto.IsStatic))]
    [MapperIgnoreTarget(nameof(FileStructureDto.StorageConfig))]
    [MapperIgnoreTarget(nameof(FileStructureDto.LocalizationResourceName))]
    public override partial void Map(FileStructure source, FileStructureDto destination);
}

public class CreateUpdateFileStructureDtoToFileStructureMapper : MapperBase<CreateUpdateFileStructureDto, FileStructure>
{
    public override FileStructure Map(CreateUpdateFileStructureDto source)
    {
        var destination = new FileStructure(Guid.NewGuid(), source.Key, source.DisplayName,
            source.AllowedFileTypes, source.AllowedExtensions, source.AllowedMimeTypes, source.MaxFileSize);
        Map(source, destination);
        return destination;
    }

    public override void Map(CreateUpdateFileStructureDto source, FileStructure destination)
    {
        destination.Apply(
            source.Key,
            source.DisplayName,
            source.Description,
            source.AllowedFileTypes,
            source.AllowedExtensions,
            source.AllowedMimeTypes,
            source.MaxFileSize,
            source.MinImageWidth,
            source.MinImageHeight,
            source.MaxImageWidth,
            source.MaxImageHeight,
            source.IsMultiple,
            source.MaxCount,
            source.IsRequired,
            source.GenerateThumbnail,
            source.ThumbnailWidth,
            source.ThumbnailHeight,
            source.EnableWebPConversion,
            source.WebPQuality,
            source.ResizeLargeImages,
            source.StorageProvider,
            source.IsPublicAccess,
            source.BaseUrl);
    }
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
[MapExtraProperties]
public partial class FileFolderToFileFolderDtoMapper : MapperBase<FileFolder, FileFolderDto>
{
    [MapperIgnoreTarget(nameof(FileFolderDto.Type))]
    [MapperIgnoreTarget(nameof(FileFolderDto.SharedWithTenants))]
    public override partial FileFolderDto Map(FileFolder source);

    [MapperIgnoreTarget(nameof(FileFolderDto.Type))]
    [MapperIgnoreTarget(nameof(FileFolderDto.SharedWithTenants))]
    public override partial void Map(FileFolder source, FileFolderDto destination);

    public override void AfterMap(FileFolder source, FileFolderDto destination)
    {
        destination.Type = source.Type switch
        {
            FolderType.TenantRoot => FolderTypeDto.TenantRoot,
            FolderType.Structure => FolderTypeDto.Structure,
            FolderType.YearMonth => FolderTypeDto.YearMonth,
            FolderType.Custom => FolderTypeDto.Custom,
            _ => FolderTypeDto.Custom
        };

        destination.SharedWithTenants = ParseSharedTenants(source.SharedWithTenants);
    }

    private static List<Guid>? ParseSharedTenants(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(json);
        }
        catch
        {
            return null;
        }
    }
}
