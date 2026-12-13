using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Channels;

/// <summary>
/// User-facing inbound ingestion. Requires <c>ChatPermissions.Inbox.Manage</c> and delegates to
/// <see cref="IChannelInboundMessageIngestor"/>. Background workers call the ingestor directly.
/// </summary>
[ExposeServices(typeof(IChannelInboundMessageAppService))]
[Authorize(ChatPermissions.Inbox.Manage)]
public class ChatInboundMessageAppService : ChatAppService, IChannelInboundMessageAppService
{
    protected IChannelInboundMessageIngestor Ingestor { get; }

    public ChatInboundMessageAppService(IChannelInboundMessageIngestor ingestor)
    {
        Ingestor = ingestor;
    }

    [UnitOfWork(IsDisabled = true)]
    public virtual Task<IngestInboundChannelMessageResult> IngestAsync(IngestInboundChannelMessageInput input)
    {
        return Ingestor.IngestAsync(input);
    }
}
