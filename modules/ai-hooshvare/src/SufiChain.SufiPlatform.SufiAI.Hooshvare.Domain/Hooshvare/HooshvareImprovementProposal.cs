using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareImprovementProposal : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }
    public virtual Guid ChatSessionId { get; protected set; }
    public virtual Guid HooshvareId { get; protected set; }
    public virtual Guid OwnerUserId { get; protected set; }
    public virtual string BaseConfigurationFingerprint { get; protected set; } = string.Empty;
    public virtual string ProposedConfigurationJson { get; protected set; } = string.Empty;
    public virtual string Rationale { get; protected set; } = string.Empty;
    public virtual HooshvareImprovementProposalStatus Status { get; protected set; }
    public virtual Guid? ReviewedBy { get; protected set; }
    public virtual DateTime? ReviewedTime { get; protected set; }
    public virtual Guid? AppliedBy { get; protected set; }
    public virtual DateTime? AppliedTime { get; protected set; }

    protected HooshvareImprovementProposal()
    {
    }

    public HooshvareImprovementProposal(
        Guid id,
        Guid? tenantId,
        Guid chatSessionId,
        Guid hooshvareId,
        Guid ownerUserId,
        string baseConfigurationFingerprint,
        string proposedConfigurationJson,
        string rationale)
        : base(id)
    {
        TenantId = tenantId;
        ChatSessionId = EnsureNotEmpty(chatSessionId, nameof(chatSessionId));
        HooshvareId = EnsureNotEmpty(hooshvareId, nameof(hooshvareId));
        OwnerUserId = EnsureNotEmpty(ownerUserId, nameof(ownerUserId));
        BaseConfigurationFingerprint = Check.Length(
            Check.NotNullOrWhiteSpace(baseConfigurationFingerprint, nameof(baseConfigurationFingerprint)),
            nameof(baseConfigurationFingerprint),
            HooshvareConsts.MaxConfigurationFingerprintLength)!;
        ProposedConfigurationJson = Check.Length(
            Check.NotNullOrWhiteSpace(proposedConfigurationJson, nameof(proposedConfigurationJson)),
            nameof(proposedConfigurationJson),
            HooshvareConsts.MaxConfigurationJsonLength)!;
        Rationale = Check.Length(
            Check.NotNullOrWhiteSpace(rationale, nameof(rationale)),
            nameof(rationale),
            HooshvareConsts.MaxProposalRationaleLength)!;
        Status = HooshvareImprovementProposalStatus.PendingReview;
    }

    public virtual void MarkReviewed(Guid reviewedBy, DateTime reviewedTime)
    {
        if (Status != HooshvareImprovementProposalStatus.PendingReview)
        {
            throw new InvalidOperationException("Only pending proposals can be reviewed.");
        }

        ReviewedBy = EnsureNotEmpty(reviewedBy, nameof(reviewedBy));
        ReviewedTime = reviewedTime;
        Status = HooshvareImprovementProposalStatus.Reviewed;
    }

    public virtual void MarkApplied(Guid appliedBy, DateTime appliedTime)
    {
        if (Status != HooshvareImprovementProposalStatus.Reviewed)
        {
            throw new InvalidOperationException("Only reviewed proposals can be applied.");
        }

        AppliedBy = EnsureNotEmpty(appliedBy, nameof(appliedBy));
        AppliedTime = appliedTime;
        Status = HooshvareImprovementProposalStatus.Applied;
    }

    public virtual void Reject(Guid reviewedBy, DateTime reviewedTime)
    {
        if (Status is HooshvareImprovementProposalStatus.Applied or HooshvareImprovementProposalStatus.Rejected)
        {
            throw new InvalidOperationException("The proposal can no longer be rejected.");
        }

        ReviewedBy = EnsureNotEmpty(reviewedBy, nameof(reviewedBy));
        ReviewedTime = reviewedTime;
        Status = HooshvareImprovementProposalStatus.Rejected;
    }

    protected static Guid EnsureNotEmpty(Guid value, string parameterName)
    {
        return value == Guid.Empty
            ? throw new ArgumentException("The value cannot be empty.", parameterName)
            : value;
    }
}
