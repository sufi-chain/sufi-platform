using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Ingests inbound messages from channel connectors into Chat sessions and messages.
/// This is an application-service contract (depends on <see cref="IApplicationService"/>);
/// it lives in the pro Channels project rather than the framework Abstractions project.
/// </summary>
public interface IChannelInboundMessageAppService : IApplicationService
{
    Task<IngestInboundChannelMessageResult> IngestAsync(IngestInboundChannelMessageInput input);
}
