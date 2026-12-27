using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Data;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

/// <summary>
/// Saves every file chosen on portal ticket create through the file store, in the caller's unit of work.
/// A separate unit of work per file commits the first blob and folder, then the next file fails
/// after the ticket row is already saved. The upload result is the metadata that gets linked.
/// </summary>
public class TicketCreateAttachmentStore : ITransientDependency
{
    private readonly IFileStorageIntegrationService _files;
    private readonly HelpDeskAttachmentStructureEnsurer _structure;
    private readonly IFileItemRepository _fileItems;
    private readonly IOptions<FileManagerOptions> _options;
    private readonly ITicketRepository? _tickets;
    private readonly IHelpDeskProjectRepository? _projects;

    public TicketCreateAttachmentStore(
        IFileStorageIntegrationService files,
        HelpDeskAttachmentStructureEnsurer structure,
        IFileItemRepository fileItems,
        IOptions<FileManagerOptions> options,
        ITicketRepository? tickets = null,
        IHelpDeskProjectRepository? projects = null)
    {
        _files = files;
        _structure = structure;
        _fileItems = fileItems;
        _options = options;
        _tickets = tickets;
        _projects = projects;
    }

    public virtual async Task<IReadOnlyList<FileReferenceDto>> SaveAsync(
        Guid ticketId,
        IReadOnlyList<CreateMyTicketAttachmentInput>? attachments,
        CancellationToken cancellationToken = default)
    {
        if (attachments == null || attachments.Count == 0)
        {
            return [];
        }

        if (attachments.Count > TicketingConsts.DefaultMaxCommentAttachmentCount)
        {
            throw new BusinessException(TicketingErrorCodes.CommentAttachmentLimitExceeded)
                .WithData("MaxCount", TicketingConsts.DefaultMaxCommentAttachmentCount);
        }

        // Open the tenant file context before the structure lookup. The structure is not
        // multi-tenant; looking it up first would pin the file context to the host database.
        await _fileItems.FindAsync(Guid.Empty, cancellationToken: cancellationToken);
        await _structure.EnsureTicketAsync(cancellationToken);

        var maxBytes = HelpDeskAttachmentStructureDefinition.ResolveMaxBytes(
            _options.Value,
            TicketingConsts.TicketCommentAttachmentStructureKey);
        var saved = new List<FileReferenceDto>(attachments.Count);
        foreach (var attachment in attachments)
        {
            var mimeType = TicketAttachmentTypePolicy.RequireMime(attachment.FileName, attachment.MimeType);
            if (attachment.Content == null || attachment.Content.Length == 0 || attachment.Content.LongLength > maxBytes)
            {
                throw new BusinessException(TicketingErrorCodes.InvalidCommentAttachmentFileSize)
                    .WithData("FileName", attachment.FileName)
                    .WithData("FileSize", attachment.Content?.LongLength ?? 0);
            }

            saved.Add(await _files.UploadAsync(new FileUploadRequest
            {
                FileName = attachment.FileName,
                Content = attachment.Content,
                MimeType = mimeType,
                StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
                FolderPath = await TicketFolderAsync(ticketId, cancellationToken),
                EntityType = TicketingConsts.TicketCommentAttachmentEntityType,
                EntityId = ticketId,
                AutoConfirm = true
            }));
        }

        return saved;
    }

    protected virtual async Task<string> TicketFolderAsync(Guid ticketId, CancellationToken cancellationToken)
    {
        if (_tickets == null || _projects == null)
        {
            return HelpDeskConsts.TicketFolderForProject(null);
        }

        var ticket = await _tickets.FindAsync(ticketId, cancellationToken: cancellationToken);
        if (ticket?.ProjectId == null)
        {
            return HelpDeskConsts.TicketFolderForProject(null);
        }

        var project = await _projects.FindAsync(ticket.ProjectId.Value, cancellationToken: cancellationToken);
        return HelpDeskConsts.TicketFolderForProject(project?.Key);
    }
}
