using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Features;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCom.Application.BusinessChannels;

public class ChannelAccountBindingLookup : IChannelAccountBindingLookup, ITransientDependency
{
    private readonly IRepository<Channel, Guid> _channels;
    private readonly IRepository<ChannelConnector, Guid> _connectors;
    private readonly IAbpLazyServiceProvider _lazyServiceProvider;

    public ChannelAccountBindingLookup(
        IRepository<Channel, Guid> channels,
        IRepository<ChannelConnector, Guid> connectors,
        IAbpLazyServiceProvider lazyServiceProvider)
    {
        _channels = channels;
        _connectors = connectors;
        _lazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task<ChannelAccountBinding?> FindAsync(
        ChannelConnectorType connectorType,
        string externalAccountKey,
        CancellationToken cancellationToken = default)
    {
        // FeatureChecker pulls DynamicFeatureDefinitionStore, whose constructor
        // takes the distributed lock. Resolve it only when a lookup runs, so a
        // host can construct this service without opening Redis.
        var features = _lazyServiceProvider.LazyGetRequiredService<IFeatureChecker>();
        if (!await features.IsEnabledAsync(SufiComFeatures.Names.Channels))
        {
            return null;
        }

        var key = ChannelAccountKey.Normalize(connectorType, externalAccountKey);
        var connector = await _connectors.FirstOrDefaultAsync(
            item => item.ConnectorType == connectorType && item.ExternalAccountKey == key,
            cancellationToken);
        if (connector == null)
        {
            return null;
        }

        var channel = await _channels.FindAsync(connector.ChannelId, cancellationToken: cancellationToken);
        if (channel == null || !channel.IsEnabled)
        {
            return null;
        }

        return new ChannelAccountBinding
        {
            ChannelId = channel.Id,
            ChannelName = channel.Name,
            QueueId = channel.DefaultQueueId,
            IsEnabled = true
        };
    }

    public virtual async Task<ChannelAccountBinding?> FindSingleEnabledAsync(
        ChannelConnectorType connectorType,
        CancellationToken cancellationToken = default)
    {
        var features = _lazyServiceProvider.LazyGetRequiredService<IFeatureChecker>();
        if (!await features.IsEnabledAsync(SufiComFeatures.Names.Channels))
        {
            return null;
        }

        var connectors = await _connectors.GetListAsync(
            item => item.ConnectorType == connectorType,
            cancellationToken: cancellationToken);
        ChannelAccountBinding? only = null;
        foreach (var connector in connectors)
        {
            var channel = await _channels.FindAsync(connector.ChannelId, cancellationToken: cancellationToken);
            if (channel == null || !channel.IsEnabled)
            {
                continue;
            }

            if (only != null)
            {
                return null;
            }

            only = new ChannelAccountBinding
            {
                ChannelId = channel.Id,
                ChannelName = channel.Name,
                QueueId = channel.DefaultQueueId,
                IsEnabled = true
            };
        }

        return only;
    }
}
