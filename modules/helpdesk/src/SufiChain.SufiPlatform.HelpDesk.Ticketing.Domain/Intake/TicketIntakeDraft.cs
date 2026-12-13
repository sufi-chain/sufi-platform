using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// One visitor or agent's in-progress intake. Later calls must prove they own it.
/// </summary>
public class TicketIntakeDraft : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid? OwnerUserId { get; protected set; }

    public string? AnonymousVisitorId { get; protected set; }

    public Guid? OrganizationUnitId { get; protected set; }

    public Guid? CategoryId { get; protected set; }

    public Guid? FormDefinitionId { get; protected set; }

    public Guid? FormRecordId { get; protected set; }

    public string? StateJson { get; protected set; }

    public bool IsComplete { get; protected set; }

    public Guid? BoundChatSessionId { get; protected set; }

    public Guid? ConsumedByTicketId { get; protected set; }

    protected TicketIntakeDraft()
    {
    }

    public TicketIntakeDraft(Guid id, Guid projectId, Guid? ownerUserId, string? anonymousVisitorId, Guid? tenantId)
        : base(id)
    {
        ProjectId = projectId;
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        AnonymousVisitorId = NormalizeVisitorId(anonymousVisitorId);
        if (ownerUserId == null && string.IsNullOrWhiteSpace(AnonymousVisitorId))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeCallerRequired);
        }
    }

    public virtual void EnsureCaller(Guid? currentUserId, string? anonymousVisitorId)
    {
        if (currentUserId.HasValue)
        {
            if (OwnerUserId != currentUserId.Value)
            {
                throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);
            }

            return;
        }

        var visitorId = NormalizeVisitorId(anonymousVisitorId);
        if (string.IsNullOrWhiteSpace(AnonymousVisitorId) ||
            !string.Equals(AnonymousVisitorId, visitorId, StringComparison.Ordinal))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);
        }
    }

    public virtual void SetProgress(
        Guid? organizationUnitId,
        Guid? categoryId,
        Guid? formDefinitionId,
        Guid? formRecordId,
        string? stateJson,
        bool isComplete)
    {
        if (ConsumedByTicketId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAlreadyUsed);
        }

        if (!string.IsNullOrEmpty(stateJson) && stateJson.Length > TicketingConsts.MaxIntakeAnswersJsonLength)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected)
                .WithData("reason", "Length");
        }

        OrganizationUnitId = organizationUnitId;
        CategoryId = categoryId;
        FormDefinitionId = formDefinitionId;
        FormRecordId = formRecordId;
        StateJson = stateJson;
        IsComplete = isComplete;
    }

    public virtual void BindChatSession(Guid chatSessionId)
    {
        if (chatSessionId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected);
        }

        if (!IsComplete)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeIncomplete);
        }

        if (ConsumedByTicketId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAlreadyUsed);
        }

        if (BoundChatSessionId.HasValue && BoundChatSessionId.Value != chatSessionId)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAlreadyUsed);
        }

        BoundChatSessionId = chatSessionId;
    }

    public virtual void Consume(Guid ticketId)
    {
        if (!IsComplete)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeIncomplete);
        }

        if (ConsumedByTicketId.HasValue && ConsumedByTicketId.Value != ticketId)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAlreadyUsed);
        }

        ConsumedByTicketId = ticketId;
    }

    public static string? NormalizeVisitorId(string? anonymousVisitorId)
    {
        var visitorId = anonymousVisitorId?.Trim();
        if (string.IsNullOrEmpty(visitorId))
        {
            return null;
        }

        if (visitorId.Length > TicketingConsts.MaxIntakeVisitorIdLength)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeCallerRequired);
        }

        return visitorId;
    }
}
