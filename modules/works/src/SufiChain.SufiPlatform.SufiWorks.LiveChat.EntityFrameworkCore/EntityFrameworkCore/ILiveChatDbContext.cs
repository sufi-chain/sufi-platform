using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;

[ConnectionStringName(HelpDeskLiveChatDbProperties.ConnectionStringName)]
public interface ILiveChatDbContext : IEfCoreDbContext
{
    DbSet<LiveChatSessionProfile> LiveChatSessionProfiles { get; }
    DbSet<LiveChatHandoffAudit> LiveChatHandoffAudits { get; }
    DbSet<LiveChatInboxConfig> LiveChatInboxConfigs { get; }
    DbSet<OperatorPresence> OperatorPresence { get; }
}
