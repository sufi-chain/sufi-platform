using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

public class KBFileAppService : SufiApplicationService, IKBFileAppService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IFileStorageIntegrationService _fileStorageIntegrationService;
    private readonly IHelpDeskProjectRepository _projects;

    public KBFileAppService(
        IKBArticleRepository articleRepository,
        IFileStorageIntegrationService fileStorageIntegrationService,
        IHelpDeskProjectRepository projects)
    {
        _articleRepository = articleRepository;
        _fileStorageIntegrationService = fileStorageIntegrationService;
        _projects = projects;
    }

    [Authorize(KnowledgeBasePermissions.Articles.ManageAttachments)]
    public virtual async Task<KBArticleAttachmentDto> UploadAsync(KBFileUploadInput input)
    {
        var article = await _articleRepository.GetAsync(input.ArticleId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        var project = await _projects.FindAsync(article.ProjectId);
        var file = await _fileStorageIntegrationService.UploadAsync(new FileUploadRequest
        {
            FileName = input.FileName,
            Content = input.Content,
            MimeType = input.MimeType,
            StructureKey = KnowledgeBaseConsts.ArticleAttachmentStructureKey,
            FolderPath = HelpDeskConsts.ArticleFolderForProject(project?.Key),
            EntityType = KnowledgeBaseConsts.ArticleAttachmentEntityType,
            EntityId = input.ArticleId,
            AutoConfirm = true,
            Alt = input.Alt
        });

        article.AddAttachment(file.Id, file.FileName, file.SizeInBytes, file.MimeType, Clock.Now);
        await _articleRepository.UpdateAsync(article);

        return await MapToDtoAsync(article.Attachments.First(x => x.FileId == file.Id));
    }

    [Authorize(KnowledgeBasePermissions.Articles.ManageAttachments)]
    public virtual async Task<KBArticleAttachmentDto> AttachExistingAsync(KBFileAttachExistingInput input)
    {
        var article = await _articleRepository.GetAsync(input.ArticleId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        var file = await _fileStorageIntegrationService.GetAsync(input.FileId);
        EnsureArticleAttachmentFile(file, input.ArticleId);

        article.AddAttachment(file.Id, file.FileName, file.SizeInBytes, file.MimeType, Clock.Now);
        await _articleRepository.UpdateAsync(article);

        return await MapToDtoAsync(article.Attachments.First(x => x.FileId == file.Id));
    }

    [Authorize(KnowledgeBasePermissions.Articles.ManageAttachments)]
    public virtual async Task<KBArticleAttachmentDto> GetAsync(Guid id)
    {
        var file = await _fileStorageIntegrationService.GetAsync(id);
        var article = await RequireOwningArticleAsync(file);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        if (article.Attachments.All(attachment => attachment.FileId != file.Id))
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound)
                .WithData("FileId", file.Id);
        }

        return new KBArticleAttachmentDto
        {
            FileId = file.Id,
            FileName = file.FileName,
            FileSize = file.SizeInBytes,
            MimeType = file.MimeType,
            Url = BuildDownloadUrl(file)
        };
    }

    protected virtual void EnsureArticleAttachmentFile(FileReferenceDto file, Guid articleId)
    {
        if (!string.Equals(file.StructureKey, KnowledgeBaseConsts.ArticleAttachmentStructureKey, StringComparison.Ordinal)
            || !string.Equals(file.EntityType, KnowledgeBaseConsts.ArticleAttachmentEntityType, StringComparison.Ordinal)
            || file.EntityId != articleId)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound)
                .WithData("FileId", file.Id);
        }
    }

    protected virtual async Task<KBArticle> RequireOwningArticleAsync(FileReferenceDto file)
    {
        if (!string.Equals(file.StructureKey, KnowledgeBaseConsts.ArticleAttachmentStructureKey, StringComparison.Ordinal)
            || !string.Equals(file.EntityType, KnowledgeBaseConsts.ArticleAttachmentEntityType, StringComparison.Ordinal)
            || file.EntityId is not Guid articleId)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound)
                .WithData("FileId", file.Id);
        }

        return await _articleRepository.FindAsync(articleId, includeDetails: true)
            ?? throw new BusinessException(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound)
                .WithData("FileId", file.Id);
    }

    [Authorize(KnowledgeBasePermissions.Articles.ManageAttachments)]
    public virtual async Task DeleteAsync(Guid articleId, Guid fileId)
    {
        var article = await _articleRepository.GetAsync(articleId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        article.RemoveAttachment(fileId);
        await _articleRepository.UpdateAsync(article);
        await _fileStorageIntegrationService.DeleteAsync(fileId);
    }

    protected virtual async Task<KBArticleAttachmentDto> MapToDtoAsync(KBArticleAttachment attachment)
    {
        var file = await _fileStorageIntegrationService.GetAsync(attachment.FileId);
        return new KBArticleAttachmentDto
        {
            FileId = attachment.FileId,
            FileName = attachment.FileName,
            FileSize = attachment.FileSize,
            MimeType = attachment.MimeType,
            AttachedAt = attachment.AttachedAt,
            Url = BuildDownloadUrl(file)
        };
    }

    protected virtual string BuildDownloadUrl(FileReferenceDto file)
    {
        if (!string.IsNullOrWhiteSpace(file.Url))
        {
            return file.Url;
        }

        var path = $"/api/file-manager/file-items/{file.Id}/download";
        if (!string.IsNullOrWhiteSpace(file.AccessToken))
        {
            path += "?token=" + Uri.EscapeDataString(file.AccessToken);
        }

        return path;
    }
}
