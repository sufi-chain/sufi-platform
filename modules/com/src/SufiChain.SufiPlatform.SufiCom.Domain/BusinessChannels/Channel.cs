using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// A named inbound channel. Owning team and default queue are the Chat operator inbox ids.
/// The channel stays disabled until <see cref="Enable"/> is called.
/// </summary>
public class Channel : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    public virtual Guid? OwningTeamId { get; protected set; }

    public virtual Guid? DefaultQueueId { get; protected set; }

    public virtual Guid? BotId { get; protected set; }

    public virtual string? DisplayName { get; protected set; }

    public virtual string? Signature { get; protected set; }

    public virtual bool IsEnabled { get; protected set; }

    public virtual ICollection<ChannelConnector> Connectors { get; protected set; } = new List<ChannelConnector>();

    protected Channel()
    {
    }

    public Channel(
        Guid id,
        Guid? tenantId,
        string name,
        Guid? owningTeamId,
        Guid? defaultQueueId,
        Guid? botId,
        string? displayName,
        string? signature)
        : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ChannelConsts.MaxNameLength).Trim();
        OwningTeamId = NormalizeId(owningTeamId);
        DefaultQueueId = NormalizeId(defaultQueueId);
        BotId = NormalizeId(botId);
        DisplayName = Normalize(displayName, ChannelConsts.MaxDisplayNameLength);
        Signature = Normalize(signature, ChannelConsts.MaxSignatureLength);
        IsEnabled = false;
    }

    public virtual void Update(
        string name,
        Guid? owningTeamId,
        Guid? defaultQueueId,
        Guid? botId,
        string? displayName,
        string? signature,
        bool isEnabled)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ChannelConsts.MaxNameLength).Trim();
        OwningTeamId = NormalizeId(owningTeamId);
        DefaultQueueId = NormalizeId(defaultQueueId);
        BotId = NormalizeId(botId);
        DisplayName = Normalize(displayName, ChannelConsts.MaxDisplayNameLength);
        Signature = Normalize(signature, ChannelConsts.MaxSignatureLength);
        IsEnabled = isEnabled;
    }

    public virtual void Enable()
    {
        IsEnabled = true;
    }

    public virtual void Disable()
    {
        IsEnabled = false;
    }

    public virtual ChannelConnector Bind(
        Guid connectorId,
        ChannelConnectorType connectorType,
        string externalAccountKey,
        ChannelAccountRegistry registry)
    {
        registry.Reserve(connectorType, externalAccountKey);
        var connector = new ChannelConnector(connectorId, TenantId, Id, connectorType, externalAccountKey);
        Connectors.Add(connector);
        return connector;
    }

    public virtual void Unbind(Guid connectorId)
    {
        var connector = Connectors.FirstOrDefault(item => item.Id == connectorId);
        if (connector != null)
        {
            Connectors.Remove(connector);
        }
    }

    private static string? Normalize(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Check.Length(value.Trim(), nameof(value), maxLength);
    }

    private static Guid? NormalizeId(Guid? id)
    {
        return id is null || id == Guid.Empty ? null : id;
    }
}
