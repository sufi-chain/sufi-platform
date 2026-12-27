using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB;

[ConnectionStringName(HelpDeskLiveChatDbProperties.ConnectionStringName)]
public interface ILiveChatMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<LiveChatSessionProfile> LiveChatSessionProfiles { get; }
    IMongoCollection<LiveChatHandoffAudit> LiveChatHandoffAudits { get; }
    IMongoCollection<LiveChatInboxConfig> LiveChatInboxConfigs { get; }
    IMongoCollection<OperatorPresence> OperatorPresence { get; }
}
