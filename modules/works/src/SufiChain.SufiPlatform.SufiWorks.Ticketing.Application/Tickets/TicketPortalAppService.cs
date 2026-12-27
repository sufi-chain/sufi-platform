using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Portal (end-user / requester) ticket app service. Every read and reply is
/// hard-scoped to the current user's own tickets. Reuses the admin DTOs but
/// never exposes admin-only transitions or internal notes.
/// </summary>
[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketPortalAppService : SufiApplicationService, ITicketPortalAppService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly TicketManager _ticketManager;
    private readonly ITicketAutomationOrchestrator _orchestrator;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IFileStorageIntegrationService _fileStorageIntegrationService;
    private readonly TicketIntakeAttacher _intakeAttacher;
    private readonly TicketCreateAttachmentStore _createAttachments;

    public TicketPortalAppService(
        ITicketRepository ticketRepository,
        TicketManager ticketManager,
        ITicketAutomationOrchestrator orchestrator,
        IUnitOfWorkManager unitOfWorkManager,
        IFileStorageIntegrationService fileStorageIntegrationService,
        TicketIntakeAttacher intakeAttacher,
        TicketCreateAttachmentStore createAttachments)
    {
        _intakeAttacher = intakeAttacher;
        _ticketRepository = ticketRepository;
        _ticketManager = ticketManager;
        _orchestrator = orchestrator;
        _unitOfWorkManager = unitOfWorkManager;
        _fileStorageIntegrationService = fileStorageIntegrationService;
        _createAttachments = createAttachments;
    }

    [Authorize(TicketingPermissions.Tickets.My)]
    public virtual async Task<TicketDto> GetMyAsync(Guid id)
    {
        var ticket = await GetOwnedTicketAsync(id);
        return await MapToDtoAsync(ticket);
    }

    [Authorize(TicketingPermissions.Tickets.My)]
    public virtual async Task<PagedResultDto<TicketListDto>> GetMyListAsync(GetMyTicketsInput input)
    {
        var sorting = string.IsNullOrWhiteSpace(input.Sorting) ? "CreationTime DESC" : input.Sorting;
        var requesterUserId = CurrentUser.GetId();

        var totalCount = await _ticketRepository.GetCountByRequesterAsync(
            requesterUserId,
            input.WorkflowStatusIds,
            input.Keyword);

        var tickets = await _ticketRepository.GetPagedListByRequesterAsync(
            requesterUserId,
            input.WorkflowStatusIds,
            input.Keyword,
            sorting,
            input.SkipCount,
            input.MaxResultCount);

        var statuses = await LoadStatusesAsync(tickets);
        return new PagedResultDto<TicketListDto>(totalCount, tickets.Select(ticket => MapToListDto(ticket, statuses)).ToList());
    }

    [Authorize(TicketingPermissions.Tickets.My)]
    public virtual async Task<TicketDto> CreateAsync(CreateMyTicketInput input)
    {
        await TicketProjectSelection.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var ticket = await _ticketManager.CreateAsync(
            input.Subject,
            input.Description,
            TicketPriority.Normal,
            requesterUserId: CurrentUser.GetId(),
            projectId: input.ProjectId,
            channelOrigin: TicketChannelOrigin.Web);

        await _intakeAttacher.ApplyAsync(
            ticket,
            input.IntakeDraftId,
            expectedChatSessionId: null,
            requireWhenConfigured: input.ProjectId.HasValue);

        var files = await SaveCreateAttachmentsAsync(ticket.Id, input.Attachments);
        TicketComment? opening = null;
        if (files.Count > 0)
        {
            // The stored file, not the name the browser sent, is what the detail page links.
            opening = _ticketManager.AddComment(
                ticket,
                HelpDeskMessageSenderKind.Visitor,
                files[0].FileName,
                isInternalNote: false);
            foreach (var file in files)
            {
                opening.AddAttachment(
                    file.Id,
                    file.FileName,
                    file.SizeInBytes,
                    file.MimeType,
                    Clock.Now,
                    TicketingConsts.DefaultMaxCommentAttachmentCount);
            }
        }

        await _ticketRepository.InsertAsync(ticket, autoSave: true);
        await _orchestrator.OnTicketCreatedAsync(ToContext(ticket));
        if (opening != null)
        {
            await _orchestrator.OnCommentAddedAsync(ToContext(ticket), opening.Id, isInternalNote: false);
        }

        var reloaded = await _ticketRepository.GetAsync(ticket.Id);
        return await MapToDtoAsync(reloaded);
    }

    /// <summary>
    /// Stores the create-form files before the ticket row is inserted. A validation error stays
    /// a business error. Any other failure becomes one localized error and leaves no ticket,
    /// because the insert has not run and the caller's unit of work rolls the blobs back.
    /// </summary>
    protected virtual async Task<IReadOnlyList<FileReferenceDto>> SaveCreateAttachmentsAsync(
        Guid ticketId,
        IReadOnlyList<CreateMyTicketAttachmentInput>? attachments)
    {
        try
        {
            return await _createAttachments.SaveAsync(ticketId, attachments);
        }
        catch (Exception ex) when (ex is not BusinessException
                                    and not UserFriendlyException
                                    and not Volo.Abp.Authorization.AbpAuthorizationException)
        {
            throw new BusinessException(TicketingErrorCodes.AttachmentsNotSaved, innerException: ex);
        }
    }

    [Authorize(TicketingPermissions.Tickets.My)]
    public virtual async Task<TicketCommentDto> ReplyAsync(Guid id, AddCommentInput input)
    {
        var ticket = await GetOwnedTicketAsync(id);

        var comment = _ticketManager.AddComment(
            ticket,
            HelpDeskMessageSenderKind.Visitor,
            input.Body,
            isInternalNote: false);

        if (input.AttachmentFileIds is { Count: > 0 })
        {
            foreach (var fileId in input.AttachmentFileIds.Distinct())
            {
                // Client KnownAttachments carry a display name the caller chose.
                // The tenant file row is the only metadata that may be stored.
                var file = await RequireTenantAttachmentAsync(ticket.Id, fileId);
                comment.AddAttachment(
                    file.Id,
                    file.FileName,
                    file.SizeInBytes,
                    file.MimeType,
                    Clock.Now,
                    TicketingConsts.DefaultMaxCommentAttachmentCount);
            }
        }

        await _ticketRepository.UpdateAsync(ticket);
        await _unitOfWorkManager.Current.SaveChangesAsync();

        await _orchestrator.OnCommentAddedAsync(ToContext(ticket), comment.Id, isInternalNote: false);
        return await MapCommentToDtoAsync(comment);
    }

    /// <summary>
    /// Loads a ticket and asserts the current user is its requester. Returns
    /// not-found (not forbidden) for tickets the user doesn't own to avoid
    /// id enumeration.
    /// </summary>
    protected virtual async Task<Ticket> GetOwnedTicketAsync(Guid id)
    {
        var ticket = await _ticketRepository.FindAsync(id, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", id);

        if (ticket.RequesterUserId != CurrentUser.GetId())
        {
            throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", id);
        }

        return ticket;
    }

    /// <summary>
    /// Loads the file from the current tenant's file store. A missing row, a different
    /// structure, or a file owned by another ticket is not attached.
    /// </summary>
    protected virtual async Task<FileReferenceDto> RequireTenantAttachmentAsync(Guid ticketId, Guid fileId)
    {
        FileReferenceDto file;
        try
        {
            file = await ReadTenantFileAsync(fileId);
        }
        catch (EntityNotFoundException)
        {
            throw UnknownAttachment(ticketId, fileId);
        }

        if (!string.Equals(file.StructureKey, TicketingConsts.TicketCommentAttachmentStructureKey, StringComparison.Ordinal)
            || (file.EntityId.HasValue && file.EntityId.Value != ticketId))
        {
            throw UnknownAttachment(ticketId, fileId);
        }

        return file;
    }

    protected virtual async Task<FileReferenceDto> ReadTenantFileAsync(Guid fileId)
    {
        var scopeFactory = LazyServiceProvider?.LazyGetService<IServiceScopeFactory>();
        if (scopeFactory == null || LazyServiceProvider?.LazyGetService<ICurrentTenant>() == null)
        {
            return await _fileStorageIntegrationService.GetAsync(fileId);
        }

        using var scope = scopeFactory.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using (tenant.Change(CurrentTenant.Id, CurrentTenant.Name))
        using (var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>()
                   .Begin(requiresNew: true, isTransactional: true))
        {
            var file = await scope.ServiceProvider.GetRequiredService<IFileStorageIntegrationService>().GetAsync(fileId);
            await uow.CompleteAsync();
            return file;
        }
    }

    private static Volo.Abp.BusinessException UnknownAttachment(Guid ticketId, Guid fileId)
        => new BusinessException(TicketingErrorCodes.CommentAttachmentNotFound)
            .WithData("TicketId", ticketId)
            .WithData("FileId", fileId);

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

    protected virtual async Task<TicketDto> MapToDtoAsync(Ticket ticket)
    {
        var dto = MapToDto(ticket);
        foreach (var comment in dto.Comments)
        {
            await StampAttachmentUrlsAsync(comment);
        }

        return dto;
    }

    protected virtual async Task<TicketCommentDto> MapCommentToDtoAsync(TicketComment comment)
    {
        var dto = MapCommentToDto(comment);
        await StampAttachmentUrlsAsync(dto);
        return dto;
    }

    protected virtual async Task StampAttachmentUrlsAsync(TicketCommentDto comment)
    {
        foreach (var attachment in comment.Attachments)
        {
            if (attachment.FileId == Guid.Empty)
            {
                continue;
            }

            var token = await _fileStorageIntegrationService.GetAccessTokenAsync(attachment.FileId);
            attachment.Url = TicketAttachmentLink.WithToken(attachment.FileId, token);
        }
    }

    protected virtual TicketDto MapToDto(Ticket ticket)
    {
        var dto = new TicketDto
        {
            Id = ticket.Id,
            TenantId = ticket.TenantId,
            Number = ticket.Number,
            Subject = ticket.Subject,
            Description = ticket.Description,
            RequesterUserId = ticket.RequesterUserId,
            RequesterContact = ticket.RequesterContact,
            WorkflowStatusId = ticket.WorkflowStatusId,
            Priority = ticket.Priority,
            ChannelOrigin = ticket.ChannelOrigin,
            ProjectId = ticket.ProjectId,
            SprintId = ticket.SprintId,
            StoryPoints = ticket.StoryPoints,
            OriginalEstimateMinutes = ticket.OriginalEstimateMinutes,
            CategoryId = ticket.CategoryId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            WorkQueueId = ticket.WorkQueueId,
            AssignedAgentId = ticket.AssignedAgentId,
            PrimaryChatSessionId = ticket.PrimaryChatSessionId,
            ResponseDueAt = ticket.ResponseDueAt,
            ResolutionDueAt = ticket.ResolutionDueAt,
            FirstRespondedAt = ticket.FirstRespondedAt,
            ResolvedAt = ticket.ResolvedAt,
            ClosedAt = ticket.ClosedAt,
            SlaStatus = ticket.SlaStatus,
            RemainingEstimateMinutes = ticket.RemainingEstimateMinutes,
            TimeSpentMinutes = ticket.TimeSpentMinutes,
            IsWaiting = ticket.TryGetBoundStatus()?.PausesSla ?? false,
            IsTerminal = (ticket.TryGetBoundStatus()?.IsFinal ?? false) || (ticket.TryGetBoundStatus()?.IsCancelled ?? false),
            PaymentState = ticket.ReadPaymentState(),
            CreationTime = ticket.CreationTime,
            CreatorId = ticket.CreatorId,
            LastModificationTime = ticket.LastModificationTime,
            LastModifierId = ticket.LastModifierId,
            // HDT-17: the requester API must not carry an internal note, even as a hidden field.
            Comments = ticket.Comments
                .Where(comment => !comment.IsInternalNote)
                .Select(MapCommentToDto)
                .ToList()
        };
        TicketIntakeDisplay.Copy(ticket, dto);
        return dto;
    }

    protected virtual async Task<IReadOnlyDictionary<Guid, TicketWorkflowStatus>> LoadStatusesAsync(IEnumerable<Ticket> tickets)
    {
        var missing = tickets
            .Where(ticket => ticket.TryGetBoundStatus() == null)
            .Select(ticket => ticket.WorkflowStatusId)
            .Distinct()
            .ToList();
        if (missing.Count == 0)
        {
            return new Dictionary<Guid, TicketWorkflowStatus>();
        }

        var workflows = LazyServiceProvider.LazyGetRequiredService<ITicketWorkflowRepository>();
        var found = await workflows.GetStatusesByIdsAsync(missing);
        return found.ToDictionary(status => status.Id);
    }

    protected virtual TicketListDto MapToListDto(Ticket ticket, IReadOnlyDictionary<Guid, TicketWorkflowStatus>? statuses = null)
    {
        var status = ticket.TryGetBoundStatus();
        if (status == null && statuses != null)
        {
            statuses.TryGetValue(ticket.WorkflowStatusId, out status);
        }

        var culture = System.Globalization.CultureInfo.CurrentUICulture.Name;
        return new TicketListDto
        {
            Id = ticket.Id,
            Number = ticket.Number,
            Subject = ticket.Subject,
            WorkflowStatusId = ticket.WorkflowStatusId,
            WorkflowStatusName = status?.Name.Resolve(culture, "en", Localize) ?? string.Empty,
            WorkflowStatusColor = status?.Color ?? string.Empty,
            PortalLabel = status?.PortalLabel.Resolve(culture, "en", Localize) ?? string.Empty,
            IsWaiting = status?.PausesSla ?? false,
            IsTerminal = (status?.IsFinal ?? false) || (status?.IsCancelled ?? false),
            Priority = ticket.Priority,
            OrganizationUnitId = ticket.OrganizationUnitId,
            WorkQueueId = ticket.WorkQueueId,
            AssignedAgentId = ticket.AssignedAgentId,
            RequesterUserId = ticket.RequesterUserId,
            SlaStatus = ticket.SlaStatus,
            ResponseDueAt = ticket.ResponseDueAt,
            ResolutionDueAt = ticket.ResolutionDueAt,
            CreationTime = ticket.CreationTime,
            PaymentState = ticket.ReadPaymentState(),
            SprintId = ticket.SprintId,
            StoryPoints = ticket.StoryPoints,
            OriginalEstimateMinutes = ticket.OriginalEstimateMinutes
        };
    }

    protected virtual string? Localize(string key)
    {
        try
        {
            return L[key];
        }
        catch (Exception)
        {
            return null;
        }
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
