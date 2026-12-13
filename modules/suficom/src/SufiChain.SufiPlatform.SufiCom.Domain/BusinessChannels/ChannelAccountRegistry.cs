using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// One external account belongs to exactly one channel.
/// </summary>
public class ChannelAccountRegistry
{
    private readonly HashSet<string> _bound = new(StringComparer.Ordinal);

    public static string Key(ChannelConnectorType connectorType, string externalAccountKey)
    {
        return ((int)connectorType).ToString() + ":" + externalAccountKey.Trim();
    }

    public virtual void Reserve(ChannelConnectorType connectorType, string externalAccountKey)
    {
        if (!_bound.Add(Key(connectorType, externalAccountKey)))
        {
            throw new BusinessException(SufiComDomainErrorCodes.ExternalAccountAlreadyBound);
        }
    }
}
