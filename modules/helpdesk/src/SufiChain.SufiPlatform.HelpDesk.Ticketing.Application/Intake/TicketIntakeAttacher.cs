using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// Copies a completed intake draft onto a new ticket. Anonymous drafts are accepted
/// only when they were already bound to the chat session being ticketed.
/// </summary>
public class TicketIntakeAttacher : ITransientDependency
{
    private readonly TicketIntakeCatalog _catalog;
    private readonly IRepository<TicketIntakeDraft, Guid> _drafts;
    private readonly ICurrentUser _currentUser;

    public TicketIntakeAttacher(
        TicketIntakeCatalog catalog,
        IRepository<TicketIntakeDraft, Guid> drafts,
        ICurrentUser currentUser)
    {
        _catalog = catalog;
        _drafts = drafts;
        _currentUser = currentUser;
    }

    public virtual async Task ApplyAsync(
        Ticket ticket,
        Guid? draftId,
        Guid? expectedChatSessionId,
        bool requireWhenConfigured)
    {
        if (draftId == null || draftId == Guid.Empty)
        {
            if (requireWhenConfigured &&
                ticket.ProjectId is Guid projectId &&
                (await _catalog.LoadAsync(projectId)).IsRequired)
            {
                throw new BusinessException(TicketingErrorCodes.IntakeRequired);
            }

            return;
        }

        var draft = await _drafts.FindAsync(draftId.Value)
                    ?? throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);

        if (expectedChatSessionId.HasValue)
        {
            if (draft.BoundChatSessionId != expectedChatSessionId.Value)
            {
                throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);
            }
        }
        else
        {
            draft.EnsureCaller(_currentUser.Id, anonymousVisitorId: null);
        }

        if (!draft.IsComplete)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeIncomplete);
        }

        if (draft.ConsumedByTicketId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAlreadyUsed);
        }

        if (ticket.ProjectId.HasValue && ticket.ProjectId.Value != draft.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeProjectMismatch);
        }

        ticket.ApplyIntake(
            draft.ProjectId,
            draft.OrganizationUnitId,
            draft.CategoryId,
            draft.FormDefinitionId,
            draft.FormRecordId,
            draft.StateJson);
        draft.Consume(ticket.Id);
        await _drafts.UpdateAsync(draft);
    }
}
