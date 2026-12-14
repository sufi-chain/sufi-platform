using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

public class ChannelConnectorRegistry : IChannelConnectorRegistry, ISingletonDependency
{
    protected IServiceProvider ServiceProvider { get; }

    private readonly Lazy<IReadOnlyDictionary<string, IChannelConnector>> _connectors;

    public ChannelConnectorRegistry(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
        _connectors = new Lazy<IReadOnlyDictionary<string, IChannelConnector>>(
            BuildConnectors,
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    protected virtual IReadOnlyDictionary<string, IChannelConnector> Connectors => _connectors.Value;

    public virtual IChannelConnector? Find(string connectorName)
    {
        if (connectorName.IsNullOrWhiteSpace())
        {
            return null;
        }

        Connectors.TryGetValue(connectorName, out var connector);
        return connector;
    }

    public virtual IReadOnlyList<IChannelConnector> GetAll()
    {
        return Connectors.Values.ToList();
    }

    /// <summary>
    /// Resolves all registered connectors lazily, isolating activation failures so a single
    /// misconfigured connector (e.g. email encryption settings not registered yet) cannot crash
    /// the whole chat/AI pipeline. Connectors that fail to activate are skipped with a warning.
    /// </summary>
    protected virtual IReadOnlyDictionary<string, IChannelConnector> BuildConnectors()
    {
        var dictionary = new Dictionary<string, IChannelConnector>(StringComparer.OrdinalIgnoreCase);

        IEnumerable<IChannelConnector> connectors;
        try
        {
            connectors = ServiceProvider.GetServices<IChannelConnector>();
        }
        catch (Exception ex)
        {
            LogActivationFailure(ex);
            return dictionary;
        }

        try
        {
            foreach (var connector in connectors)
            {
                IChannelConnector? resolved = connector;
                if (resolved == null)
                {
                    continue;
                }

                try
                {
                    if (resolved.Name.IsNullOrWhiteSpace())
                    {
                        continue;
                    }

                    if (!dictionary.ContainsKey(resolved.Name))
                    {
                        dictionary[resolved.Name] = resolved;
                    }
                }
                catch (Exception ex)
                {
                    LogActivationFailure(ex);
                }
            }
        }
        catch (Exception ex)
        {
            // A connector failed to activate during enumeration. Keep whatever resolved before
            // the failure and degrade gracefully.
            LogActivationFailure(ex);
        }

        return dictionary;
    }

    protected virtual void LogActivationFailure(Exception exception)
    {
        try
        {
            ServiceProvider
                .GetService<ILogger<ChannelConnectorRegistry>>()?
                .LogWarning(exception,
                    "A channel connector failed to activate and will be skipped. " +
                    "Channel dispatch for that channel is unavailable until the dependency is registered.");
        }
        catch
        {
            // Logging is best-effort; the registry must never throw out of BuildConnectors.
        }
    }
}
