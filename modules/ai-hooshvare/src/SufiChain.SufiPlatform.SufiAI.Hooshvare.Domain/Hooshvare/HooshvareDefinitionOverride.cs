using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareDefinitionOverride : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }
    public virtual Guid HooshvareId { get; protected set; }
    public virtual string ConfigurationJson { get; protected set; } = string.Empty;
    public virtual int BaseSeedEntityVersion { get; protected set; }
    public virtual string BaseSeedConfigurationFingerprint { get; protected set; } = string.Empty;

    protected HooshvareDefinitionOverride()
    {
    }

    public HooshvareDefinitionOverride(
        Guid id,
        Guid? tenantId,
        Guid hooshvareId,
        string configurationJson,
        int baseSeedEntityVersion,
        string baseSeedConfigurationFingerprint)
        : base(id)
    {
        TenantId = tenantId;
        HooshvareId = hooshvareId == Guid.Empty
            ? throw new ArgumentException("The value cannot be empty.", nameof(hooshvareId))
            : hooshvareId;
        SetConfiguration(configurationJson, baseSeedEntityVersion, baseSeedConfigurationFingerprint);
    }

    public virtual void SetConfiguration(
        string configurationJson,
        int baseSeedEntityVersion,
        string baseSeedConfigurationFingerprint)
    {
        if (baseSeedEntityVersion < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseSeedEntityVersion));
        }

        ConfigurationJson = Check.Length(
            Check.NotNullOrWhiteSpace(configurationJson, nameof(configurationJson)),
            nameof(configurationJson),
            HooshvareConsts.MaxConfigurationJsonLength)!;
        BaseSeedEntityVersion = baseSeedEntityVersion;
        BaseSeedConfigurationFingerprint = Check.Length(
            Check.NotNullOrWhiteSpace(baseSeedConfigurationFingerprint, nameof(baseSeedConfigurationFingerprint)),
            nameof(baseSeedConfigurationFingerprint),
            HooshvareConsts.MaxConfigurationFingerprintLength)!;
    }

    public virtual bool IsSeedStale(int currentSeedEntityVersion, string currentSeedConfigurationFingerprint)
    {
        return BaseSeedEntityVersion != currentSeedEntityVersion
            || !string.Equals(
                BaseSeedConfigurationFingerprint,
                currentSeedConfigurationFingerprint,
                StringComparison.Ordinal);
    }
}
