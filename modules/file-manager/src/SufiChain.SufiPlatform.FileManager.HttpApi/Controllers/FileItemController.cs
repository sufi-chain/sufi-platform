using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.Permissions;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Http;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.FileManager.Controllers;

[Area(FileManagerRemoteServiceConsts.ModuleName)]
[RemoteService(Name = FileManagerRemoteServiceConsts.RemoteServiceName)]
[Route("api/file-manager/file-items")]
public class FileItemController : SufiControllerBase, IFileItemAppService
{
    private readonly IFileItemAppService _fileItemAppService;
    private readonly FileManagerOptions _options;
    private readonly ILogger<FileItemController> _logger;
    private readonly IExceptionToErrorInfoConverter? _exceptionConverter;
    private readonly IHttpExceptionStatusCodeFinder? _statusCodeFinder;

    // Default threshold: 10MB - files larger than this use streaming to avoid memory pressure
    private const long DefaultStreamingThresholdBytes = 10 * 1024 * 1024;

    public FileItemController(
        IFileItemAppService fileItemAppService,
        IOptions<FileManagerOptions> options,
        ILogger<FileItemController> logger,
        IExceptionToErrorInfoConverter? exceptionConverter = null,
        IHttpExceptionStatusCodeFinder? statusCodeFinder = null)
    {
        _fileItemAppService = fileItemAppService;
        _options = options.Value;
        _logger = logger;
        _exceptionConverter = exceptionConverter;
        _statusCodeFinder = statusCodeFinder;
        LocalizationResource = typeof(SufiFileManagerResource);
    }

    [NonAction]
    public Task<UploadValidationResult> ValidateUploadAsync(string fileName, string mimeType, string? structureKey, long fileSize)
    {
        return _fileItemAppService.ValidateUploadAsync(fileName, mimeType, structureKey, fileSize);
    }

    [HttpPost]
    [Route("upload-json")]
    [RequestSizeLimit(500 * 1024 * 1024)] // 500MB limit
    [IgnoreAntiforgeryToken]
    public virtual Task<FileItemDto> UploadAsync([FromBody] UploadFileInput input)
    {
        return _fileItemAppService.UploadAsync(input);
    }

    [HttpGet]
    [Route("upload")]
    [IgnoreAntiforgeryToken]
    public virtual IActionResult UploadGetNotAllowed()
    {
        return StatusCode(405, new
        {
            error = new
            {
                message = L["UploadRequiresPost"].Value
            }
        });
    }

    [HttpPost]
    [Route("upload")]
    [RequestSizeLimit(500 * 1024 * 1024)] // 500MB limit
    [RequestFormLimits(MultipartBodyLengthLimit = 500 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [IgnoreAntiforgeryToken] // XHR uploads use bearer token auth, not cookies with antiforgery
    public virtual async Task<IActionResult> UploadFromFormAsync([FromForm] UploadFileFormRequest request)
    {
        var file = request.File;
        if (file == null || file.Length == 0)
            return BadRequest(new { error = new { message = L[FileManagerErrorCodes.NoFileProvided].Value } });

        var maxFileSizeBytes = (long)_options.MaxUploadFileSizeMB * 1024 * 1024;
        if (file.Length > maxFileSizeBytes)
            return BadRequest(new { error = new { message = L["FileSizeExceedsMaximum", _options.MaxUploadFileSizeMB].Value } });

        try
        {
            // Validate mime/extension/size against structure without throwing (avoids app service exception)
            var validation = await _fileItemAppService.ValidateUploadAsync(file.FileName, ResolveContentType(file), request.StructureKey, file.Length);
            if (!validation.IsValid)
                return BadRequest(new { error = new { message = UploadValidationMessages.Localize(L, validation) } });

            // Determine threshold for streaming vs in-memory processing
            var streamingThreshold = (long)_options.MaxInMemoryFileSizeMB * 1024 * 1024;
            if (streamingThreshold <= 0)
            {
                streamingThreshold = DefaultStreamingThresholdBytes;
            }

            // For large files, use streaming upload (memory efficient)
            if (file.Length > streamingThreshold)
            {
                var streamInput = new UploadFileStreamInput
                {
                    FileName = file.FileName,
                    ContentStream = file.OpenReadStream(),
                    ContentLength = file.Length,
                    MimeType = ResolveContentType(file),
                    StructureKey = request.StructureKey,
                    EntityType = request.EntityType,
                    EntityId = request.EntityId,
                    FolderId = request.FolderId,
                    FolderPath = request.FolderPath,
                    AutoConfirm = request.AutoConfirm,
                    Alt = request.Alt,
                    SkipProcessing = request.SkipProcessing
                };

                var result = await _fileItemAppService.UploadStreamAsync(streamInput);
                return new JsonResult(result);
            }

            // For smaller files, use in-memory processing (allows image/video processing)
            using var stream = file.OpenReadStream();
            using var memoryStream = new MemoryStream((int)file.Length); // Pre-allocate capacity
            await stream.CopyToAsync(memoryStream);
            var buffer = memoryStream.ToArray();

            var uploadInput = new UploadFileInput
            {
                FileName = file.FileName,
                Content = buffer,
                MimeType = ResolveContentType(file),
                StructureKey = request.StructureKey,
                EntityType = request.EntityType,
                EntityId = request.EntityId,
                FolderId = request.FolderId,
                FolderPath = request.FolderPath,
                AutoConfirm = request.AutoConfirm,
                Alt = request.Alt
            };

            var dto = await _fileItemAppService.UploadAsync(uploadInput);
            return new JsonResult(dto);
        }
        catch (UserFriendlyException ex)
        {
            return BadRequest(new { error = new { message = ex.Message } });
        }
        catch (BusinessException ex)
        {
            return CreateBusinessErrorResult(ex, file.FileName, file.Length, request.StructureKey);
        }
        catch (Exception ex)
        {
            return CreateUploadErrorResult(ex, file.FileName, file.Length, request.StructureKey);
        }
    }

    [HttpPost]
    [Route("upload-stream")]
    [RequestSizeLimit(500 * 1024 * 1024)] // 500MB limit
    [RequestFormLimits(MultipartBodyLengthLimit = 500 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [IgnoreAntiforgeryToken] // XHR uploads use bearer token auth, not cookies with antiforgery
    public virtual async Task<IActionResult> UploadStreamAsync([FromForm] UploadFileFormRequest request)
    {
        var file = request.File;
        if (file == null || file.Length == 0)
            return BadRequest(new { error = new { message = L[FileManagerErrorCodes.NoFileProvided].Value } });

        var maxFileSizeBytes = (long)_options.MaxUploadFileSizeMB * 1024 * 1024;
        if (file.Length > maxFileSizeBytes)
            return BadRequest(new { error = new { message = L["FileSizeExceedsMaximum", _options.MaxUploadFileSizeMB].Value } });

        try
        {
            var validation = await _fileItemAppService.ValidateUploadAsync(file.FileName, ResolveContentType(file), request.StructureKey, file.Length);
            if (!validation.IsValid)
                return BadRequest(new { error = new { message = UploadValidationMessages.Localize(L, validation) } });

            // Always use streaming for this endpoint
            var streamInput = new UploadFileStreamInput
            {
                FileName = file.FileName,
                ContentStream = file.OpenReadStream(),
                ContentLength = file.Length,
                MimeType = ResolveContentType(file),
                StructureKey = request.StructureKey,
                EntityType = request.EntityType,
                EntityId = request.EntityId,
                FolderId = request.FolderId,
                FolderPath = request.FolderPath,
                AutoConfirm = request.AutoConfirm,
                Alt = request.Alt,
                SkipProcessing = request.SkipProcessing
            };

            var result = await _fileItemAppService.UploadStreamAsync(streamInput);
            return new JsonResult(result);
        }
        catch (UserFriendlyException ex)
        {
            return BadRequest(new { error = new { message = ex.Message } });
        }
        catch (BusinessException ex)
        {
            return CreateBusinessErrorResult(ex, file.FileName, file.Length, request.StructureKey);
        }
        catch (Exception ex)
        {
            return CreateUploadErrorResult(ex, file.FileName, file.Length, request.StructureKey);
        }
    }

    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

    /// <summary>
    /// Browsers on Windows often send an empty or generic content type for text formats such as
    /// <c>.md</c>; infer it from the extension so structure MIME allow-lists can match.
    /// </summary>
    private static string ResolveContentType(IFormFile file)
    {
        var contentType = file.ContentType;
        if (!string.IsNullOrWhiteSpace(contentType)
            && !string.Equals(contentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return contentType;
        }

        return ContentTypeProvider.TryGetContentType(file.FileName, out var inferred)
            ? inferred
            : contentType ?? string.Empty;
    }

    private IActionResult CreateBusinessErrorResult(BusinessException exception, string fileName, long fileLength, string? structureKey)
    {
        _logger.LogWarning(exception,
            "File upload refused. FileName: {FileName}, Size: {Size}, StructureKey: {StructureKey}, Code: {Code}",
            fileName,
            fileLength,
            structureKey,
            exception.Code);

        RemoteServiceErrorInfo? info = null;
        if (_exceptionConverter != null)
        {
            info = _exceptionConverter.Convert(exception, options =>
            {
                options.SendExceptionsDetailsToClients = false;
                options.SendStackTraceToClients = false;
            });
        }

        var status = _statusCodeFinder == null
            ? StatusCodes.Status403Forbidden
            : (int)_statusCodeFinder.GetStatusCode(HttpContext, exception);
        var message = string.IsNullOrWhiteSpace(info?.Message) ? exception.Message : info!.Message;
        return StatusCode(status, new
        {
            error = new
            {
                message,
                code = exception.Code ?? info?.Code,
                details = info?.Details ?? message
            }
        });
    }

    private IActionResult CreateUploadErrorResult(Exception exception, string fileName, long fileLength, string? structureKey)
    {
        _logger.LogError(exception,
            "File upload failed. FileName: {FileName}, Size: {Size}, StructureKey: {StructureKey}",
            fileName,
            fileLength,
            structureKey);

        var message = UploadFailedMessage();
        return StatusCode(500, new
        {
            error = new
            {
                message,
                details = message
            }
        });
    }

    private string UploadFailedMessage()
    {
        try
        {
            return L["UploadFailed"].Value ?? "UploadFailed";
        }
        catch (Exception)
        {
            return "UploadFailed";
        }
    }

    [HttpPost]
    [Route("upload-multiple-json")]
    [RequestSizeLimit(500 * 1024 * 1024)] // 500MB limit
    [IgnoreAntiforgeryToken]
    public virtual Task<ListResultDto<FileItemDto>> UploadMultipleAsync([FromBody] UploadMultipleFileInput input)
    {
        return _fileItemAppService.UploadMultipleAsync(input);
    }

    [HttpPost]
    [Route("upload-multiple")]
    [RequestSizeLimit(500 * 1024 * 1024)] // 500MB limit
    [RequestFormLimits(MultipartBodyLengthLimit = 500 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [IgnoreAntiforgeryToken] // XHR uploads use bearer token auth, not cookies with antiforgery
    public virtual async Task<ListResultDto<FileItemDto>> UploadMultipleFromFormAsync([FromForm] UploadMultipleFilesFormRequest request)
    {
        var files = request.Files;
        if (files == null || files.Count == 0)
        {
            throw new BusinessException(FileManagerErrorCodes.NoFileProvided);
        }

        var results = new List<FileItemDto>();
        var streamingThreshold = (long)_options.MaxInMemoryFileSizeMB * 1024 * 1024;
        if (streamingThreshold <= 0)
        {
            streamingThreshold = DefaultStreamingThresholdBytes;
        }

        foreach (var file in files)
        {
            // For large files, use streaming
            if (file.Length > streamingThreshold)
            {
                var streamInput = new UploadFileStreamInput
                {
                    FileName = file.FileName,
                    ContentStream = file.OpenReadStream(),
                    ContentLength = file.Length,
                    MimeType = ResolveContentType(file),
                    StructureKey = request.StructureKey,
                    EntityType = request.EntityType,
                    EntityId = request.EntityId,
                    FolderId = request.FolderId,
                    FolderPath = request.FolderPath,
                    AutoConfirm = request.AutoConfirm,
                    Alt = request.Alt,
                    SkipProcessing = true // Skip processing for large files in batch upload
                };

                var result = await _fileItemAppService.UploadStreamAsync(streamInput);
                results.Add(result);
            }
            else
            {
                // For smaller files, use in-memory processing
                using var stream = file.OpenReadStream();
                using var memoryStream = new MemoryStream((int)file.Length);
                await stream.CopyToAsync(memoryStream);
                var buffer = memoryStream.ToArray();

                var singleInput = new UploadFileInput
                {
                    FileName = file.FileName,
                    Content = buffer,
                    MimeType = ResolveContentType(file),
                    StructureKey = request.StructureKey,
                    EntityType = request.EntityType,
                    EntityId = request.EntityId,
                    FolderId = request.FolderId,
                    FolderPath = request.FolderPath,
                    AutoConfirm = request.AutoConfirm,
                    Alt = request.Alt
                };

                var result = await _fileItemAppService.UploadAsync(singleInput);
                results.Add(result);
            }
        }

        return new ListResultDto<FileItemDto>(results);
    }

    [HttpGet]
    [Route("{id:guid}")]
    public virtual Task<FileItemDto> GetAsync(Guid id)
    {
        return _fileItemAppService.GetAsync(id);
    }

    [HttpGet]
    public virtual Task<PagedResultDto<FileItemDto>> GetListAsync([FromQuery] GetFileListInput input)
    {
        return _fileItemAppService.GetListAsync(input);
    }

    [HttpGet]
    [Route("{id:guid}/download")]
    [AllowAnonymous]
    public virtual async Task<IActionResult> DownloadAsync(Guid id, [FromQuery] string? token = null)
    {
        var result = await _fileItemAppService.GetDownloadContentAsync(id, token);
        if (result.IsForbidden)
            return Denied();
        if (result.Content?.Content == null)
            return NotFound();

        var contentType = FileDownloadHeaders.ContentType(result.Content.FileName, result.Content.MimeType);
        if (!string.IsNullOrWhiteSpace(result.Content.FileName))
        {
            Response.Headers.ContentDisposition = FileDownloadHeaders.DispositionFor(
                result.Content.FileName,
                contentType,
                result.Content.PublicStructure);
        }

        return File(result.Content.Content, contentType);
    }

    [HttpGet]
    [Route("{id:guid}/stream")]
    [AllowAnonymous]
    public virtual async Task<IActionResult> StreamAsync(Guid id, [FromQuery] string? token = null)
    {
        var result = await _fileItemAppService.GetStreamContentAsync(id, token);
        if (result.IsForbidden)
            return Denied();
        if (result.Content?.Stream == null)
            return NotFound();
        var contentType = FileDownloadHeaders.ContentType(result.Content.FileName, result.Content.MimeType);
        if (result.Content.PublicStructure && FileDownloadHeaders.IsWebFont(result.Content.FileName, contentType)
            && !string.IsNullOrWhiteSpace(result.Content.FileName))
        {
            Response.Headers.ContentDisposition = FileDownloadHeaders.Inline(result.Content.FileName);
        }

        return File(result.Content.Stream, contentType, enableRangeProcessing: true);
    }

    [HttpGet]
    [Route("{id:guid}/thumbnail")]
    [AllowAnonymous]
    public virtual async Task<IActionResult> GetThumbnailAsync(Guid id, [FromQuery] string? token = null)
    {
        var result = await _fileItemAppService.GetThumbnailContentAsync(id, token);
        if (result.IsForbidden)
            return Denied();
        if (result.Content?.Content == null)
            return NotFound(L[FileManagerErrorCodes.ThumbnailNotAvailable].Value);
        return File(result.Content.Content, FileDownloadHeaders.NormalizeContentType(result.Content.MimeType));
    }

    /// <summary>
    /// A signed-out caller gets 401. A signed-in caller without access gets 403.
    /// Status codes stay on the API response and do not redirect to the access-denied page.
    /// </summary>
    private IActionResult Denied()
    {
        var authenticated = User?.Identity?.IsAuthenticated == true;
        return StatusCode(authenticated ? StatusCodes.Status403Forbidden : StatusCodes.Status401Unauthorized);
    }

    [HttpPut]
    [Route("{id:guid}/content")]
    [RequestSizeLimit(50 * 1024 * 1024)] // 50MB limit for edited images
    [IgnoreAntiforgeryToken]
    public virtual async Task<FileItemDto> ReplaceContentAsync(Guid id, [FromBody] ReplaceFileContentInput input)
    {
        if (input?.Content == null || input.Content.Length == 0)
        {
            throw new BusinessException(FileManagerErrorCodes.ContentRequired);
        }
        return await _fileItemAppService.ReplaceContentAsync(id, input);
    }

    [HttpPost]
    [Route("save-as/{sourceId:guid}")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [IgnoreAntiforgeryToken]
    public virtual async Task<FileItemDto> SaveAsAsync(Guid sourceId, [FromBody] SaveAsFileInput input)
    {
        if (input?.Content == null || input.Content.Length == 0)
        {
            throw new BusinessException(FileManagerErrorCodes.ContentRequired);
        }
        if (input.SourceId != sourceId)
        {
            throw new BusinessException(FileManagerErrorCodes.SourceIdMismatch);
        }
        return await _fileItemAppService.SaveAsAsync(sourceId, input);
    }

    [HttpPut]
    [Route("{id:guid}/metadata")]
    public virtual Task<FileItemDto> UpdateMetadataAsync(Guid id, UpdateFileMetadataInput input)
    {
        return _fileItemAppService.UpdateMetadataAsync(id, input);
    }

    [HttpPost]
    [Route("{id:guid}/confirm")]
    public virtual Task<FileItemDto> ConfirmAsync(Guid id)
    {
        return _fileItemAppService.ConfirmAsync(id);
    }

    [HttpDelete]
    [Route("{id:guid}")]
    public virtual Task DeleteAsync(Guid id)
    {
        return _fileItemAppService.DeleteAsync(id);
    }

    [HttpPost]
    [Route("delete-many")]
    public virtual Task DeleteManyAsync([FromBody] Guid[] ids)
    {
        return _fileItemAppService.DeleteManyAsync(ids);
    }

    [HttpGet]
    [Route("storage-quota")]
    [Authorize(FileManagerPermissions.FileItems.Default)]
    public virtual Task<StorageQuotaDto> GetStorageQuotaAsync()
    {
        return _fileItemAppService.GetStorageQuotaAsync();
    }

    [HttpGet]
    [Route("statistics")]
    public virtual Task<FileStatisticsDto> GetStatisticsAsync()
    {
        return _fileItemAppService.GetStatisticsAsync();
    }

    [HttpGet]
    [Route("{id:guid}/download-url")]
    public virtual Task<string> GetDownloadUrlAsync(Guid id)
    {
        return _fileItemAppService.GetDownloadUrlAsync(id);
    }

    [HttpGet]
    [Route("{id:guid}/thumbnail-url")]
    public virtual Task<string> GetThumbnailUrlAsync(Guid id)
    {
        return _fileItemAppService.GetThumbnailUrlAsync(id);
    }

    [HttpGet]
    [Route("{id:guid}/temporary-access-url")]
    public virtual Task<string> GetTemporaryAccessUrlAsync(Guid id, [FromQuery] int durationMinutes = 1440)
    {
        return _fileItemAppService.GetTemporaryAccessUrlAsync(id, durationMinutes);
    }

    [HttpPost]
    [Route("{id:guid}/temporary-access-url/revoke")]
    public virtual Task RevokeTemporaryAccessUrlsAsync(Guid id)
    {
        return _fileItemAppService.RevokeTemporaryAccessUrlsAsync(id);
    }

    [NonAction]
    public virtual Task<FileShareContentResultDto> GetSharedContentAsync(string token)
    {
        return _fileItemAppService.GetSharedContentAsync(token);
    }

    [NonAction]
    Task<FileItemDto> IFileItemAppService.UploadForIntegrationAsync(UploadFileInput input)
        => _fileItemAppService.UploadForIntegrationAsync(input);

    [NonAction]
    Task<FileItemDto> IFileItemAppService.UploadStreamAsync(UploadFileStreamInput input)
        => _fileItemAppService.UploadStreamAsync(input);

    [NonAction]
    Task<FileContentResultDto> IFileItemAppService.GetDownloadContentAsync(Guid id, string? token)
        => _fileItemAppService.GetDownloadContentAsync(id, token);

    [NonAction]
    Task<StreamContentResultDto> IFileItemAppService.GetStreamContentAsync(Guid id, string? token)
        => _fileItemAppService.GetStreamContentAsync(id, token);

    [NonAction]
    Task<FileContentResultDto> IFileItemAppService.GetThumbnailContentAsync(Guid id, string? token)
        => _fileItemAppService.GetThumbnailContentAsync(id, token);

    [HttpPost]
    [Route("{id:guid}/archive")]
    public virtual Task ArchiveAsync(Guid id, [FromQuery] string? reason = null)
    {
        return _fileItemAppService.ArchiveAsync(id, reason);
    }

    [HttpPost]
    [Route("archive-old")]
    public virtual Task<int> ArchiveOldFilesAsync([FromBody] ArchiveOldFilesInput input)
    {
        return _fileItemAppService.ArchiveOldFilesAsync(input);
    }

    [HttpPost]
    [Route("{id:guid}/restore")]
    public virtual Task RestoreFromArchiveAsync(Guid id)
    {
        return _fileItemAppService.RestoreFromArchiveAsync(id);
    }

    [HttpGet]
    [Route("archived")]
    public virtual Task<PagedResultDto<FileItemDto>> GetArchivedFilesAsync([FromQuery] GetArchivedFilesInput input)
    {
        return _fileItemAppService.GetArchivedFilesAsync(input);
    }

}
