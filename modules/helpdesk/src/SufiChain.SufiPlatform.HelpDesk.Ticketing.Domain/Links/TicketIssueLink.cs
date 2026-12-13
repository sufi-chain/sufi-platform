using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

/// <summary>
/// One directed issue link. The source ticket shows the outward name. The target ticket shows the inward name.
/// A symmetric type still stores a single row.
/// </summary>
public class TicketIssueLink : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid LinkTypeId { get; protected set; }

    public Guid SourceTicketId { get; protected set; }

    public Guid TargetTicketId { get; protected set; }

    protected TicketIssueLink()
    {
    }

    public TicketIssueLink(Guid id, Guid? tenantId, Guid linkTypeId, Guid sourceTicketId, Guid targetTicketId)
        : base(id)
    {
        if (linkTypeId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.IssueLinkTypeNotFound)
                .WithData("LinkTypeId", linkTypeId);
        }

        TicketIssueLinkRules.EnsureDistinct(sourceTicketId, targetTicketId);
        TenantId = tenantId;
        LinkTypeId = linkTypeId;
        SourceTicketId = sourceTicketId;
        TargetTicketId = targetTicketId;
    }

    public virtual TicketIssueLinkDirection DirectionFrom(Guid ticketId)
    {
        if (ticketId == SourceTicketId)
        {
            return TicketIssueLinkDirection.Outward;
        }

        if (ticketId == TargetTicketId)
        {
            return TicketIssueLinkDirection.Inward;
        }

        throw new BusinessException(TicketingErrorCodes.IssueLinkNotFound)
            .WithData("TicketId", ticketId);
    }

    public virtual Guid OtherTicketId(Guid ticketId)
    {
        if (ticketId == SourceTicketId)
        {
            return TargetTicketId;
        }

        if (ticketId == TargetTicketId)
        {
            return SourceTicketId;
        }

        throw new BusinessException(TicketingErrorCodes.IssueLinkNotFound)
            .WithData("TicketId", ticketId);
    }
}
