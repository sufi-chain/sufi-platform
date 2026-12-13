using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Registers the channel connector registry and channel implementations.
/// The abstractions (IChannel, IChannelConnector, ISmsChannel, IVoiceChannel, etc.) live in the
/// framework SufiChain.SufiPlatform.SufiCom.Abstractions project and are available via ProjectReference.
/// </summary>
public class SufiComChannelsModule : AbpModule
{
}
