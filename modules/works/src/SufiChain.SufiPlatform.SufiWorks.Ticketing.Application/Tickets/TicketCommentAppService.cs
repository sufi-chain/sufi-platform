using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Email;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp.Data;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Features;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketCommentAppService : SufiApplicationService, ITicketCommentAppService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly TicketManager _ticketManager;
    private readonly ITicketAutomationOrchestrator _orchestrator;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IFileStorageIntegrationService _fileStorageIntegrationService;

    public TicketCommentAppService(
        ITicketRepository ticketRepository,
        TicketManager ticketManager,
        ITicketAutomationOrchestrator orchestrator,
        IUnitOfWorkManager unitOfWorkManager,
        IFileStorageIntegrationService fileStorageIntegrationService)
    {
        _ticketRepository = ticketRepository;
        _ticketManager = ticketManager;
        _orchestrator = orchestrator;
        _unitOfWorkManager = unitOfWorkManager;
        _fileStorageIntegrationService = fileStorageIntegrationService;
    }

    [Authorize(TicketingPermissions.Comments.Create)]
    public virtual async Task<TicketCommentDto> AddReplyAsync(Guid ticketId, AddCommentInput input)
    {
        var comment = await AddCommentAsync(ticketId, input, isInternalNote: false, senderKind: HelpDeskMessageSenderKind.Operator);
        return await StampAsync(MapCommentToDto(comment));
    }

    [Authorize(TicketingPermissions.Comments.Create)]
    public virtual async Task<TicketCommentDto> AddInternalNoteAsync(Guid ticketId, AddCommentInput input)
    {
        var comment = await AddCommentAsync(ticketId, input, isInternalNote: true, senderKind: HelpDeskMessageSenderKind.InternalNote);
        return await StampAsync(MapCommentToDto(comment));
    }

    [Authorize(TicketingPermissions.Comments.Default)]
    public virtual async Task<List<TicketCommentDto>> GetListAsync(Guid ticketId)
    {
        var ticket = await GetAccessibleTicketAsync(ticketId);

        var comments = ticket.Comments.OrderBy(c => c.CreationTime).Select(MapCommentToDto).ToList();
        await TicketAttachmentLink.StampAsync(_fileStorageIntegrationService, comments);
        return comments;
    }

    [Authorize(TicketingPermissions.Comments.ManageAttachments)]
    public virtual async Task DeleteAttachmentAsync(Guid ticketId, Guid commentId, Guid fileId)
    {
        var ticket = await GetAccessibleTicketAsync(ticketId);

        var comment = ticket.GetComment(commentId);
        comment.RemoveAttachment(fileId);
        await _ticketRepository.UpdateAsync(ticket);

        // FileManager byte deletion is wired in Phase 11b (ITicketFileAppService).
    }

    protected virtual async Task<Ticket> GetAccessibleTicketAsync(Guid ticketId)
    {
        var ticket = await _ticketRepository.FindAsync(ticketId, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
        return ticket;
    }

    protected virtual async Task<TicketComment> AddCommentAsync(Guid ticketId, AddCommentInput input, bool isInternalNote, HelpDeskMessageSenderKind senderKind)
    {
        var ticket = await GetAccessibleTicketAsync(ticketId);

        var comment = _ticketManager.AddComment(ticket, senderKind, input.Body, isInternalNote);
        await AttachPendingFilesAsync(comment, input.AttachmentFileIds);
        await SendAgentEmailReplyAsync(ticket, input.Body, isInternalNote);
        await LazyServiceProvider.LazyGetRequiredService<TicketMentionNotifier>().NotifyAsync(ticket, input.Body);
        await _ticketRepository.UpdateAsync(ticket);
        await _unitOfWorkManager.Current.SaveChangesAsync();

        await _orchestrator.OnCommentAddedAsync(ToContext(ticket), comment.Id, isInternalNote);
        return comment;
    }

    protected virtual async Task SendAgentEmailReplyAsync(Ticket ticket, string body, bool isInternalNote)
    {
        if (!TicketAgentEmailReply.ShouldSend(ticket.ChannelOrigin, isInternalNote))
        {
            return;
        }

        var to = TicketAgentEmailReply.CustomerAddress(ticket.RequesterContact);
        var mailer = LazyServiceProvider.LazyGetService<ITicketAgentReplyMailer>();
        if (mailer == null || string.IsNullOrWhiteSpace(to))
        {
            throw new BusinessException(TicketAgentReplyMail.OutboundNotConfigured);
        }

        var stored = ticket.GetProperty<string>(TicketEmailThread.MessageIdsKey);
        var inReplyTo = TicketAgentEmailReply.LastMessageId(stored);
        var messageId = await mailer.SendAsync(new TicketAgentReplyMail
        {
            To = to,
            Subject = TicketAgentEmailReply.Subject(ticket.Subject),
            Body = body,
            InReplyToMessageId = inReplyTo,
            References = stored
        });
        ticket.SetProperty(TicketEmailThread.MessageIdsKey, TicketEmailThread.Append(stored, messageId));
    }

    protected virtual async Task AttachPendingFilesAsync(TicketComment comment, List<Guid>? fileIds)
    {
        if (fileIds == null || fileIds.Count == 0)
        {
            return;
        }

        foreach (var fileId in fileIds.Distinct())
        {
            var file = await _fileStorageIntegrationService.GetAsync(fileId);
            comment.AddAttachment(
                file.Id,
                file.FileName,
                file.SizeInBytes,
                file.MimeType,
                Clock.Now,
                TicketingConsts.DefaultMaxCommentAttachmentCount);
        }
    }

    protected virtual TicketAutomationContext ToContext(Ticket ticket)
    {
        return new TicketAutomationContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            TicketNumber = ticket.Number,
            ProjectId = ticket.ProjectId,
            CategoryId = ticket.CategoryId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            AssignedAgentId = ticket.AssignedAgentId,
            RequesterUserId = ticket.RequesterUserId,
            PrimaryChatSessionId = ticket.PrimaryChatSessionId,
            Priority = ticket.Priority,
            WorkflowStatusId = ticket.WorkflowStatusId,
            Subject = ticket.Subject,
            CreatedAt = ticket.CreationTime
        };
    }

    protected virtual async Task<TicketCommentDto> StampAsync(TicketCommentDto comment)
    {
        await TicketAttachmentLink.StampAsync(_fileStorageIntegrationService, [comment]);
        return comment;
    }

    protected virtual TicketCommentDto MapCommentToDto(TicketComment comment)
    {
        return new TicketCommentDto
        {
            Id = comment.Id,
            TicketId = comment.TicketId,
            SenderKind = comment.SenderKind,
            Body = comment.Body,
            IsInternalNote = comment.IsInternalNote,
            AuthorUserId = comment.AuthorUserId,
            CreationTime = comment.CreationTime,
            CreatorId = comment.CreatorId,
            Attachments = comment.Attachments.Select(a => new TicketAttachmentDto
            {
                FileId = a.FileId,
                FileName = a.FileName,
                FileSize = a.FileSize,
                MimeType = a.MimeType,
                AttachedAt = a.AttachedAt,
                Url = TicketAttachmentLink.DownloadPath(a.FileId)
            }).ToList()
        };
    }
}
