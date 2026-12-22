using System.Text.Json;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.FileItems;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Storage;

/// <summary>
/// File storage service that uses File-Manager module
/// </summary>
public class FileManagerStorageService : IAIFileStorageService, ITransientDependency
{
    private readonly FileItemManager _fileItemManager;
    private readonly IFileItemRepository _fileItemRepository;
    private readonly IFileItemAppService _fileItemAppService;
    private readonly ILogger<FileManagerStorageService> _logger;

    public FileManagerStorageService(
        FileItemManager fileItemManager,
        IFileItemRepository fileItemRepository,
        IFileItemAppService fileItemAppService,
        ILogger<FileManagerStorageService> logger)
    {
        _fileItemManager = fileItemManager;
        _fileItemRepository = fileItemRepository;
        _fileItemAppService = fileItemAppService;
        _logger = logger;
    }

    public bool IsFileManagerAvailable => true;

    public async Task<FileStorageResult> UploadFileAsync(
        byte[] content,
        string fileName,
        string mimeType,
        string workspaceName,
        string capability,
        Guid? sourceEntityId = null,
        object? metadata = null)
    {
        _logger.LogInformation(
            "Uploading file to File-Manager: {FileName}, Size: {Size} bytes, Workspace: {Workspace}, Capability: {Capability}",
            fileName,
            content.Length,
            workspaceName,
            capability);

        var directoryPath = GenerateDirectoryPath(workspaceName, capability);

        var customMetadata = new
        {
            WorkspaceName = workspaceName,
            Capability = capability,
            OriginalFileName = fileName,
            UploadedAt = DateTime.UtcNow,
            AdditionalMetadata = metadata
        };

        var uploaded = await _fileItemAppService.UploadForIntegrationAsync(new UploadFileInput
        {
            FileName = fileName,
            Content = content,
            MimeType = mimeType,
            StructureKey = FileStructureKeys.AI,
            FolderPath = directoryPath,
            EntityId = sourceEntityId,
            AutoConfirm = true,
            Alt = JsonSerializer.Serialize(customMetadata)
        });

        var fileUrl = await _fileItemAppService.GetDownloadUrlAsync(uploaded.Id);

        _logger.LogInformation(
            "File uploaded successfully to File-Manager. FileId: {FileId}, Path: {BlobName}",
            uploaded.Id,
            uploaded.BlobName);

        return new FileStorageResult
        {
            FileId = uploaded.Id,
            FileUrl = fileUrl,
            SizeInBytes = content.Length,
            StorageLocation = "FileManager",
            BlobPath = uploaded.BlobName
        };
    }

    public async Task DeleteFileAsync(Guid fileId)
    {
        _logger.LogInformation("Deleting file from File-Manager: {FileId}", fileId);

        var fileItem = await _fileItemRepository.GetAsync(fileId);
        await _fileItemManager.DeleteAsync(fileItem);

        _logger.LogInformation("File deleted successfully from File-Manager: {FileId}", fileId);
    }

    public async Task<string> GetFileUrlAsync(Guid fileId)
    {
        return await _fileItemAppService.GetDownloadUrlAsync(fileId);
    }

    public async Task<byte[]> GetFileContentAsync(Guid fileId)
    {
        var contentResult = await _fileItemAppService.GetDownloadContentAsync(fileId, null);
        
        if (contentResult.Content == null)
        {
            throw new BusinessException(AIErrorCodes.FileNotFound)
                .WithData("FileId", fileId);
        }

        return contentResult.Content.Content;
    }

    private string GenerateDirectoryPath(string workspaceName, string capability)
    {
        var now = DateTime.UtcNow;
        var sanitizedWorkspace = SanitizePathSegment(workspaceName);
        var sanitizedCapability = SanitizePathSegment(capability);
        
        return $"/ai/{sanitizedWorkspace}/{sanitizedCapability}/{now:yyyy-MM}";
    }

    private string SanitizePathSegment(string segment)
    {
        if (string.IsNullOrWhiteSpace(segment))
        {
            return "default";
        }

        // Remove invalid path characters
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        foreach (var c in invalid)
        {
            segment = segment.Replace(c, '-');
        }

        return segment.ToLowerInvariant();
    }
}
