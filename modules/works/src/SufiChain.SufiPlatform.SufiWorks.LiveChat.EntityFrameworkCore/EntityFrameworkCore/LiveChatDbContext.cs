using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;

[ConnectionStringName(HelpDeskLiveChatDbProperties.ConnectionStringName)]
public class LiveChatDbContext : AbpDbContext<LiveChatDbContext>, ILiveChatDbContext
{
    public DbSet<LiveChatSessionProfile> LiveChatSessionProfiles { get; set; } = null!;
    public DbSet<LiveChatHandoffAudit> LiveChatHandoffAudits { get; set; } = null!;
    public DbSet<LiveChatInboxConfig> LiveChatInboxConfigs { get; set; } = null!;
    public DbSet<OperatorPresence> OperatorPresence { get; set; } = null!;

    public LiveChatDbContext(DbContextOptions<LiveChatDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureLiveChat();
    }
}
