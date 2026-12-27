using System.Text;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

public class KBFileImportService : SufiApplicationService, IKBFileImportService
{
    private static readonly string[] SupportedExtensions = [".docx", ".pdf", ".html", ".htm", ".txt", ".md"];

    private readonly IFileStorageIntegrationService _fileStorageIntegrationService;
    private readonly KBArticleContentConverter _contentConverter;
    private readonly IHelpDeskProjectRepository? _projects;

    public KBFileImportService(
        IFileStorageIntegrationService fileStorageIntegrationService,
        KBArticleContentConverter contentConverter,
        IHelpDeskProjectRepository? projects = null)
    {
        _fileStorageIntegrationService = fileStorageIntegrationService;
        _contentConverter = contentConverter;
        _projects = projects;
    }

    [Authorize(KnowledgeBasePermissions.Articles.ImportFiles)]
    public virtual async Task<KBImportedFileDto> ImportFileAsync(KBFileImportInput input)
    {
        using var automated = KnowledgeBasePublicationAmbient.Begin(KnowledgeBaseAutomatedCaller.Import);
        ValidateSupportedFile(input.FileName);

        var file = await _fileStorageIntegrationService.UploadAsync(new FileUploadRequest
        {
            FileName = input.FileName,
            Content = input.Content,
            MimeType = input.MimeType,
            StructureKey = KnowledgeBaseConsts.ArticleAttachmentStructureKey,
            FolderPath = await ArticleFolderAsync(input.ProjectId),
            EntityType = KnowledgeBaseConsts.ArticleAttachmentEntityType,
            AutoConfirm = true
        });

        return new KBImportedFileDto
        {
            FileId = file.Id,
            FileName = file.FileName,
            MimeType = file.MimeType,
            FileSize = file.SizeInBytes,
            Markdown = ConvertBytesToMarkdown(input.Content, input.FileName)
        };
    }

    [Authorize(KnowledgeBasePermissions.Articles.ImportFiles)]
    public virtual async Task<string> ConvertToMarkdownAsync(Guid fileId)
    {
        using var automated = KnowledgeBasePublicationAmbient.Begin(KnowledgeBaseAutomatedCaller.Import);
        await EnsureImportFileAsync(fileId);
        var content = await GetContentWithRetryAsync(fileId);
        ValidateSupportedFile(content.FileName);
        return ConvertBytesToMarkdown(content.Content, content.FileName);
    }

    /// <summary>
    /// A file uploaded from the import dialog can be read before its upload request has committed,
    /// which made the first import fail (sufi-chain#457). Retry briefly before giving up.
    /// </summary>
    protected virtual async Task EnsureImportFileAsync(Guid fileId)
    {
        FileReferenceDto? file = null;
        var delays = RetryDelays;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                file = await _fileStorageIntegrationService.GetAsync(fileId);
                break;
            }
            catch (Exception ex) when (attempt < delays.Length && IsNotReadyYet(ex))
            {
                await Task.Delay(delays[attempt]);
            }
        }

        if (file == null
            || !string.Equals(file.StructureKey, KnowledgeBaseConsts.ArticleAttachmentStructureKey, StringComparison.Ordinal)
            || !string.Equals(file.EntityType, KnowledgeBaseConsts.ArticleAttachmentEntityType, StringComparison.Ordinal))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound)
                .WithData("FileId", fileId);
        }
    }

    protected virtual async Task<FileContentBytesDto> GetContentWithRetryAsync(Guid fileId)
    {
        var delays = RetryDelays;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await _fileStorageIntegrationService.GetContentAsync(fileId);
            }
            catch (Exception ex) when (attempt < delays.Length && IsNotReadyYet(ex))
            {
                await Task.Delay(delays[attempt]);
            }
        }
    }

    protected virtual TimeSpan[] RetryDelays { get; } =
        [TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(750), TimeSpan.FromMilliseconds(1500)];

    protected static bool IsNotReadyYet(Exception ex) =>
        ex is EntityNotFoundException
        || (ex is BusinessException business && business.Code == "SufiFileManager:FileContentNotFound");

    protected virtual string ConvertBytesToMarkdown(byte[] content, string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is ".md" or ".txt")
        {
            return DetectText(content);
        }

        if (extension is ".html" or ".htm")
        {
            return ConvertHtmlToMarkdown(DetectText(content));
        }

        return $"<!-- Imported {Path.GetFileName(fileName)}. Rich document conversion requires the optional Phase 3 converter libraries. -->";
    }

    protected virtual async Task<string> ArticleFolderAsync(Guid? projectId)
    {
        if (_projects == null || !projectId.HasValue)
        {
            return HelpDeskConsts.ArticleFolderForProject(null);
        }

        var project = await _projects.FindAsync(projectId.Value);
        return HelpDeskConsts.ArticleFolderForProject(project?.Key);
    }

    protected virtual string ConvertHtmlToMarkdown(string html)
    {
        return _contentConverter.ConvertHtmlToMarkdown(html);
    }

    protected virtual string DetectText(byte[] content)
    {
        return KnowledgeBaseImportText.Decode(content);
    }

    protected virtual void ValidateSupportedFile(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!SupportedExtensions.Contains(extension))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.UnsupportedImportFileType)
                .WithData("FileName", fileName)
                .WithData("SupportedExtensions", string.Join(", ", SupportedExtensions));
        }
    }
}
