using MongoDB.Driver;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.MongoDB;

[ConnectionStringName(HelpDeskLiveChatDbProperties.ConnectionStringName)]
public interface ILiveChatMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<LiveChatSessionProfile> LiveChatSessionProfiles { get; }
    IMongoCollection<LiveChatHandoffAudit> LiveChatHandoffAudits { get; }
    IMongoCollection<LiveChatInboxConfig> LiveChatInboxConfigs { get; }
    IMongoCollection<OperatorPresence> OperatorPresence { get; }
}
