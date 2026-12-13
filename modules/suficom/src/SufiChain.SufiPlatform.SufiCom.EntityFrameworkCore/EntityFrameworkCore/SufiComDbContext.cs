using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;

[ConnectionStringName(SufiComDbProperties.ConnectionStringName)]
public class SufiComDbContext : AbpDbContext<SufiComDbContext>, ISufiComDbContext
{
    public DbSet<ChannelMessageAudit> ChannelMessageAudits { get; set; }
    public DbSet<ChannelMessageStatsDaily> ChannelMessageStatsDaily { get; set; }
    public DbSet<MessageTemplate> MessageTemplates { get; set; }
    public DbSet<InboxNotification> InboxNotifications { get; set; }
    public DbSet<TelegramConnection> TelegramConnections { get; set; }
    public DbSet<TelegramBotConnection> TelegramBotConnections { get; set; }
    public DbSet<Channel> Channels { get; set; }
    public DbSet<ChannelConnector> ChannelConnectors { get; set; }
    public DbSet<OperatorQueue> OperatorQueues { get; set; }

    public SufiComDbContext(DbContextOptions<SufiComDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSufiCom();
    }

    public DbSet<TelegramConnectionRateLimit> TelegramConnectionRateLimits { get; set; }
}
