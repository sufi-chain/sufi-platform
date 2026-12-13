using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// One external account bound to one channel.
/// </summary>
public class ChannelConnector : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid ChannelId { get; protected set; }

    public virtual ChannelConnectorType ConnectorType { get; protected set; }

    public virtual string ExternalAccountKey { get; protected set; } = string.Empty;

    protected ChannelConnector()
    {
    }

    public ChannelConnector(
        Guid id,
        Guid? tenantId,
        Guid channelId,
        ChannelConnectorType connectorType,
        string externalAccountKey)
        : base(id)
    {
        TenantId = tenantId;
        ChannelId = channelId;
        ConnectorType = connectorType;
        ExternalAccountKey = Check.NotNullOrWhiteSpace(
            externalAccountKey,
            nameof(externalAccountKey),
            ChannelConsts.MaxExternalAccountKeyLength).Trim();
    }
}
