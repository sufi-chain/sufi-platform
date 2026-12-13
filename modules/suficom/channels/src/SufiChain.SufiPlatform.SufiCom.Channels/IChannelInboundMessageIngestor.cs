using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// Server-side ingestion of inbound connector messages for the current tenant, with no
/// permission check and no HTTP endpoint. For trusted callers that run without a user, such as
/// background workers (sufi-chain#458). User-facing code uses
/// <see cref="IChannelInboundMessageAppService"/>, which requires the inbox permission.
/// </summary>
public interface IChannelInboundMessageIngestor
{
    Task<IngestInboundChannelMessageResult> IngestAsync(IngestInboundChannelMessageInput input);
}
