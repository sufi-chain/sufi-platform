using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Storage;

/// <summary>
/// Fallback file storage service that uses blob storage directly (when File-Manager is not available)
/// </summary>
public class DefaultBlobStorageService : IAIFileStorageService, ITransientDependency
{
    private readonly IBlobContainer _blobContainer;
    private readonly ILogger<DefaultBlobStorageService> _logger;

    public DefaultBlobStorageService(
        IBlobContainer blobContainer,
        ILogger<DefaultBlobStorageService> logger)
    {
        _blobContainer = blobContainer;
        _logger = logger;
    }

    public bool IsFileManagerAvailable => false;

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
            "Uploading file to blob storage (File-Manager not available): {FileName}, Size: {Size} bytes",
            fileName,
            content.Length);

        // Generate blob path: ai/{workspace}/{capability}/{yyyy-MM}/{guid}.ext
        var fileId = Guid.NewGuid();
        var blobPath = fileId.ToString("N");

        await _blobContainer.SaveAsync(blobPath, content, overrideExisting: true);

        _logger.LogInformation(
            "File uploaded successfully to blob storage. FileId: {FileId}, Path: {BlobPath}",
            fileId,
            blobPath);

        // Note: In blob storage mode, we don't have a proper URL generation mechanism
        // This would need to be configured based on your blob storage provider
        var fileUrl = $"/api/ai/files/{fileId}";

        return new FileStorageResult
        {
            FileId = fileId,
            FileUrl = fileUrl,
            SizeInBytes = content.Length,
            StorageLocation = "BlobStorage",
            BlobPath = blobPath
        };
    }

    public async Task DeleteFileAsync(Guid fileId)
    {
        _logger.LogInformation("Deleting file from blob storage: {FileId}", fileId);
        await _blobContainer.DeleteAsync(BlobName(fileId));
    }

    public async Task<string> GetFileUrlAsync(Guid fileId)
    {
        // Return a simple URL - actual implementation depends on your setup
        return $"/api/ai/files/{fileId}";
    }

    public async Task<byte[]> GetFileContentAsync(Guid fileId)
    {
        var content = await _blobContainer.GetAllBytesOrNullAsync(BlobName(fileId));
        if (content == null)
        {
            throw new BusinessException(AIErrorCodes.FileNotFound)
                .WithData("FileId", fileId);
        }

        return content;
    }

    private static string BlobName(Guid fileId) => fileId.ToString("N");
}
