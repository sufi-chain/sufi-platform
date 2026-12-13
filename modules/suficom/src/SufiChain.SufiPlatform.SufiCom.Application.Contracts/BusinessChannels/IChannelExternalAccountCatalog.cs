namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

/// <summary>
/// Optional catalog of accounts a channel can bind. Modules register their own catalog.
/// Not an HTTP API.
/// </summary>
public interface IChannelExternalAccountCatalog
{
    ChannelConnectorType ConnectorType { get; }

    Task<List<ChannelOptionDto>> ListAsync();

    Task<bool> ExistsAsync(string externalAccountKey);
}
