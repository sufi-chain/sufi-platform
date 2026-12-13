using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvarePlaygroundSessionState : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }
    public virtual Guid ChatSessionId { get; protected set; }
    public virtual Guid HooshvareId { get; protected set; }
    public virtual Guid OwnerUserId { get; protected set; }
    public virtual string DraftConfigurationJson { get; protected set; } = string.Empty;
    public virtual string BaseConfigurationFingerprint { get; protected set; } = string.Empty;
    public virtual string? LastPreviewJson { get; protected set; }

    protected HooshvarePlaygroundSessionState()
    {
    }

    public HooshvarePlaygroundSessionState(
        Guid id,
        Guid? tenantId,
        Guid chatSessionId,
        Guid hooshvareId,
        Guid ownerUserId,
        string draftConfigurationJson,
        string baseConfigurationFingerprint)
        : base(id)
    {
        TenantId = tenantId;
        ChatSessionId = EnsureNotEmpty(chatSessionId, nameof(chatSessionId));
        HooshvareId = EnsureNotEmpty(hooshvareId, nameof(hooshvareId));
        OwnerUserId = EnsureNotEmpty(ownerUserId, nameof(ownerUserId));
        UpdateDraft(draftConfigurationJson, baseConfigurationFingerprint);
    }

    public virtual void UpdateDraft(string draftConfigurationJson, string baseConfigurationFingerprint)
    {
        DraftConfigurationJson = Check.Length(
            Check.NotNullOrWhiteSpace(draftConfigurationJson, nameof(draftConfigurationJson)),
            nameof(draftConfigurationJson),
            HooshvareConsts.MaxConfigurationJsonLength)!;

        BaseConfigurationFingerprint = Check.Length(
            Check.NotNullOrWhiteSpace(baseConfigurationFingerprint, nameof(baseConfigurationFingerprint)),
            nameof(baseConfigurationFingerprint),
            HooshvareConsts.MaxConfigurationFingerprintLength)!;
    }

    public virtual void SetLastPreview(string? lastPreviewJson)
    {
        LastPreviewJson = lastPreviewJson.IsNullOrWhiteSpace()
            ? null
            : Check.Length(lastPreviewJson, nameof(lastPreviewJson), HooshvareConsts.MaxPreviewJsonLength);
    }

    protected static Guid EnsureNotEmpty(Guid value, string parameterName)
    {
        return value == Guid.Empty
            ? throw new ArgumentException("The value cannot be empty.", parameterName)
            : value;
    }
}
