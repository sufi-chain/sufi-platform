using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Data;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

public class TicketFileAppService : SufiApplicationService, ITicketFileAppService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IFileStorageIntegrationService _fileStorageIntegrationService;
    private readonly HelpDeskAttachmentStructureEnsurer _attachmentStructure;
    private readonly IOptions<FileManagerOptions>? _fileManagerOptions;
    private readonly IHelpDeskProjectRepository? _projects;

    public TicketFileAppService(
        ITicketRepository ticketRepository,
        IFileStorageIntegrationService fileStorageIntegrationService,
        HelpDeskAttachmentStructureEnsurer attachmentStructure,
        IOptions<FileManagerOptions>? fileManagerOptions = null,
        IHelpDeskProjectRepository? projects = null)
    {
        _ticketRepository = ticketRepository;
        _fileStorageIntegrationService = fileStorageIntegrationService;
        _attachmentStructure = attachmentStructure;
        _fileManagerOptions = fileManagerOptions;
        _projects = projects;
    }

    [Authorize]
    public virtual async Task<TicketPendingAttachmentDto> UploadPendingAsync(TicketComposerUploadInput input)
    {
        var ticket = await _ticketRepository.FindAsync(input.TicketId)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", input.TicketId);
        // The requester's grant is the ticket itself. Portal users have no project
        // grants, so an unscoped or self-created ticket must not fail project scope.
        if (ticket.RequesterUserId != CurrentUser.Id)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
        }

        await EnsureCanUploadPendingAsync(ticket);
        var mimeType = PrepareUpload(input.FileName, input.MimeType, input.Content);
        var request = new FileUploadRequest
        {
            FileName = input.FileName,
            Content = input.Content,
            MimeType = mimeType,
            StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
            FolderPath = await TicketFolderAsync(ticket.ProjectId),
            EntityType = TicketingConsts.TicketCommentAttachmentEntityType,
            EntityId = ticket.Id,
            AutoConfirm = true
        };

        // The circuit can already hold a host-database file context. A new scope
        // resolves the tenant database, which is where the following reply reads.
        return await UploadInTenantScopeAsync(request);
    }

    protected virtual async Task<TicketPendingAttachmentDto> UploadInTenantScopeAsync(FileUploadRequest request)
    {
        var scopeFactory = LazyServiceProvider?.LazyGetService<IServiceScopeFactory>();
        if (scopeFactory == null || LazyServiceProvider?.LazyGetService<ICurrentTenant>() == null)
        {
            await _attachmentStructure.EnsureTicketAsync();
            return MapPending(await _fileStorageIntegrationService.UploadAsync(request));
        }

        using var scope = scopeFactory.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using (tenant.Change(CurrentTenant.Id, CurrentTenant.Name))
        using (var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
                   .Begin(requiresNew: true, isTransactional: true))
        {
            // FileStructure is not multi-tenant, so looking it up first opens the file
            // context on the host connection. EF then reuses that scoped context for the
            // file row. Touch a file item first so the context is the tenant database,
            // which is where the reply reads.
            var fileItems = scope.ServiceProvider.GetRequiredService<IFileItemRepository>();
            await fileItems.FindAsync(Guid.Empty);
            await scope.ServiceProvider.GetRequiredService<HelpDeskAttachmentStructureEnsurer>().EnsureTicketAsync();
            var file = await scope.ServiceProvider.GetRequiredService<IFileStorageIntegrationService>().UploadAsync(request);
            await uow.CompleteAsync();
            return MapPending(file);
        }
    }

    private static TicketPendingAttachmentDto MapPending(FileReferenceDto file)
    {
        return new TicketPendingAttachmentDto
        {
            FileId = file.Id,
            FileName = file.FileName,
            FileSize = file.SizeInBytes,
            MimeType = file.MimeType
        };
    }

    [Authorize(TicketingPermissions.Comments.ManageAttachments)]
    public virtual async Task<TicketCommentAttachmentDto> UploadAsync(TicketFileUploadInput input)
    {
        var ticket = await _ticketRepository.FindAsync(input.TicketId, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", input.TicketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);

        var comment = ticket.GetComment(input.CommentId);
        var mimeType = PrepareUpload(input.FileName, input.MimeType, input.Content);
        await _attachmentStructure.EnsureTicketAsync();

        var file = await _fileStorageIntegrationService.UploadAsync(new FileUploadRequest
        {
            FileName = input.FileName,
            Content = input.Content,
            MimeType = mimeType,
            StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
            FolderPath = await TicketFolderAsync(ticket.ProjectId),
            EntityType = TicketingConsts.TicketCommentAttachmentEntityType,
            EntityId = comment.Id,
            AutoConfirm = true,
            Alt = input.Alt
        });

        comment.AddAttachment(file.Id, file.FileName, file.SizeInBytes, file.MimeType, Clock.Now, TicketingConsts.DefaultMaxCommentAttachmentCount);
        await _ticketRepository.UpdateAsync(ticket);
        await EnsureAccessTokenAsync(file);

        return MapAttachmentDto(comment.Id, file);
    }

    [Authorize(TicketingPermissions.Comments.ManageAttachments)]
    public virtual async Task<TicketCommentAttachmentDto> AttachExistingAsync(TicketFileAttachExistingInput input)
    {
        var ticket = await _ticketRepository.FindAsync(input.TicketId, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", input.TicketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);

        var comment = ticket.GetComment(input.CommentId);
        var file = await _fileStorageIntegrationService.GetAsync(input.FileId);
        EnsureAttachableFile(file, ticket, input.CommentId);

        if (comment.Attachments.All(attachment => attachment.FileId != file.Id))
        {
            comment.AddAttachment(file.Id, file.FileName, file.SizeInBytes, file.MimeType, Clock.Now, TicketingConsts.DefaultMaxCommentAttachmentCount);
            await _ticketRepository.UpdateAsync(ticket);
        }

        await EnsureAccessTokenAsync(file);

        return MapAttachmentDto(comment.Id, file);
    }

    [Authorize(TicketingPermissions.Comments.Default)]
    public virtual async Task<TicketCommentAttachmentDto> GetAsync(Guid fileId)
    {
        var file = await _fileStorageIntegrationService.GetAsync(fileId);
        var ticket = await RequireOwningTicketAsync(file);
        await EnsureTicketFileAccessAsync(ticket);
        await EnsureAccessTokenAsync(file);
        return new TicketCommentAttachmentDto
        {
            FileId = file.Id,
            FileName = file.FileName,
            FileSize = file.SizeInBytes,
            MimeType = file.MimeType,
            Url = BuildDownloadUrl(file)
        };
    }

    [Authorize(TicketingPermissions.Comments.ManageAttachments)]
    public virtual async Task DeleteAsync(Guid ticketId, Guid commentId, Guid fileId)
    {
        var ticket = await _ticketRepository.FindAsync(ticketId, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);

        var comment = ticket.GetComment(commentId);

        // Only the comment author or the ticket assignee may remove an attachment.
        var currentUserId = CurrentUser.Id;
        if (currentUserId != comment.AuthorUserId && currentUserId != ticket.AssignedAgentId)
        {
            throw new BusinessException(TicketingErrorCodes.CommentAttachmentNotFound)
                .WithData("CommentId", commentId)
                .WithData("FileId", fileId);
        }

        comment.RemoveAttachment(fileId);
        await _ticketRepository.UpdateAsync(ticket);

        var file = await _fileStorageIntegrationService.GetAsync(fileId);
        if (IsReusableProjectFile(file, ticket.ProjectId))
        {
            return;
        }

        await _fileStorageIntegrationService.DeleteAsync(fileId);
    }

    protected virtual Task<bool> HasPermissionAsync(string permission) =>
        AuthorizationService.IsGrantedAsync(permission);

    protected virtual string PrepareUpload(string fileName, string mimeType, byte[]? content)
    {
        var normalized = TicketAttachmentTypePolicy.RequireMime(fileName, mimeType);
        if (content == null || content.Length == 0 || content.LongLength > GetMaxAttachmentBytes())
        {
            throw new BusinessException(TicketingErrorCodes.InvalidCommentAttachmentFileSize)
                .WithData("FileName", fileName)
                .WithData("FileSize", content?.LongLength ?? 0);
        }

        return normalized;
    }

    protected virtual long GetMaxAttachmentBytes()
        => HelpDeskAttachmentStructureDefinition.ResolveMaxBytes(_fileManagerOptions?.Value);

    protected virtual async Task EnsureCanUploadPendingAsync(Ticket ticket)
    {
        if (await HasPermissionAsync(TicketingPermissions.Comments.ManageAttachments))
        {
            return;
        }

        var isOwner = ticket.RequesterUserId.HasValue &&
                      ticket.RequesterUserId == CurrentUser.Id &&
                      await HasPermissionAsync(TicketingPermissions.Tickets.My);

        if (!isOwner)
        {
            throw new AbpAuthorizationException(
                $"Given policy has not granted: {TicketingPermissions.Comments.ManageAttachments}");
        }
    }

    protected virtual async Task<string> TicketFolderAsync(Guid? projectId)
    {
        if (_projects == null || !projectId.HasValue)
        {
            return HelpDeskConsts.TicketFolderForProject(null);
        }

        var project = await _projects.FindAsync(projectId.Value);
        return HelpDeskConsts.TicketFolderForProject(project?.Key);
    }

    protected virtual TicketCommentAttachmentDto MapAttachmentDto(Guid commentId, FileReferenceDto file)
    {
        return new TicketCommentAttachmentDto
        {
            FileId = file.Id,
            CommentId = commentId,
            FileName = file.FileName,
            FileSize = file.SizeInBytes,
            MimeType = file.MimeType,
            AttachedAt = Clock.Now,
            Url = BuildDownloadUrl(file)
        };
    }

    protected virtual void EnsureAttachableFile(FileReferenceDto file, Ticket ticket, Guid commentId)
    {
        if (IsPendingTicketFile(file, ticket.Id, commentId) || IsReusableProjectFile(file, ticket.ProjectId))
        {
            return;
        }

        throw new BusinessException(TicketingErrorCodes.CommentAttachmentNotFound)
            .WithData("FileId", file.Id);
    }

    protected virtual bool IsPendingTicketFile(FileReferenceDto file, Guid ticketId, Guid? commentId = null)
    {
        return string.Equals(file.StructureKey, TicketingConsts.TicketCommentAttachmentStructureKey, StringComparison.Ordinal)
            && string.Equals(file.EntityType, TicketingConsts.TicketCommentAttachmentEntityType, StringComparison.Ordinal)
            && file.EntityId is Guid entityId
            && (entityId == ticketId || entityId == commentId);
    }

    protected virtual bool IsReusableProjectFile(FileReferenceDto file, Guid? projectId)
    {
        return projectId.HasValue
            && string.Equals(file.StructureKey, TicketingConsts.TicketCommentAttachmentStructureKey, StringComparison.Ordinal)
            && string.Equals(file.EntityType, TicketingConsts.ProjectAttachmentEntityType, StringComparison.Ordinal)
            && file.EntityId == projectId;
    }

    protected virtual async Task<Ticket> RequireOwningTicketAsync(FileReferenceDto file)
    {
        if (string.Equals(file.StructureKey, TicketingConsts.TicketCommentAttachmentStructureKey, StringComparison.Ordinal)
            && string.Equals(file.EntityType, TicketingConsts.TicketCommentAttachmentEntityType, StringComparison.Ordinal)
            && file.EntityId is Guid entityId)
        {
            var owned = await _ticketRepository.FindAsync(entityId, includeDetails: true)
                ?? await _ticketRepository.FindByCommentIdAsync(entityId, includeDetails: true);
            if (owned != null)
            {
                return owned;
            }
        }

        if (string.Equals(file.StructureKey, TicketingConsts.TicketCommentAttachmentStructureKey, StringComparison.Ordinal))
        {
            var attached = await _ticketRepository.FindByAttachmentFileIdAsync(file.Id, includeDetails: true);
            if (attached != null)
            {
                return attached;
            }
        }

        throw new BusinessException(TicketingErrorCodes.CommentAttachmentNotFound)
            .WithData("FileId", file.Id);
    }

    protected virtual async Task EnsureTicketFileAccessAsync(Ticket ticket)
    {
        if (ticket.RequesterUserId.HasValue && ticket.RequesterUserId == CurrentUser.Id)
        {
            return;
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
    }

    protected virtual async Task EnsureAccessTokenAsync(FileReferenceDto file)
    {
        if (!string.IsNullOrWhiteSpace(file.AccessToken))
        {
            return;
        }

        file.AccessToken = await _fileStorageIntegrationService.GetAccessTokenAsync(file.Id);
    }

    protected virtual string BuildDownloadUrl(FileReferenceDto file)
    {
        if (!string.IsNullOrWhiteSpace(file.Url))
        {
            return file.Url;
        }

        return TicketAttachmentLink.WithToken(file.Id, file.AccessToken);
    }
}
