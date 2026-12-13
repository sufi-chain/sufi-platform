using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore;

[ConnectionStringName(HelpDeskLiveChatDbProperties.ConnectionStringName)]
public interface ILiveChatDbContext : IEfCoreDbContext
{
    DbSet<LiveChatSessionProfile> LiveChatSessionProfiles { get; }
    DbSet<LiveChatHandoffAudit> LiveChatHandoffAudits { get; }
    DbSet<LiveChatInboxConfig> LiveChatInboxConfigs { get; }
    DbSet<OperatorPresence> OperatorPresence { get; }
}
