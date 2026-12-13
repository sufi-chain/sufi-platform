using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;

/// <summary>
/// Live chat inboxes a channel can bind. The inbox id is the external account key.
/// </summary>
public class LiveChatChannelAccountCatalog : IChannelExternalAccountCatalog, ITransientDependency
{
    private readonly ILiveChatInboxConfigRepository _inboxes;

    public LiveChatChannelAccountCatalog(ILiveChatInboxConfigRepository inboxes)
    {
        _inboxes = inboxes;
    }

    public ChannelConnectorType ConnectorType => ChannelConnectorType.LiveChatInbox;

    public virtual async Task<List<ChannelOptionDto>> ListAsync()
    {
        var inboxes = await _inboxes.GetListAsync();
        return inboxes
            .OrderBy(inbox => inbox.Name)
            .Select(inbox => new ChannelOptionDto
            {
                Id = inbox.Id,
                Name = inbox.Name
            })
            .ToList();
    }

    public virtual async Task<bool> ExistsAsync(string externalAccountKey)
    {
        if (!Guid.TryParse(externalAccountKey, out var inboxId))
        {
            return false;
        }

        return await _inboxes.FindAsync(inboxId) != null;
    }
}
