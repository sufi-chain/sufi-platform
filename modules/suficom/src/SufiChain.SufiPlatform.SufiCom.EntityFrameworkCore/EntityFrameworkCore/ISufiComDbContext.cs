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
public interface ISufiComDbContext : IEfCoreDbContext
{
    DbSet<ChannelMessageAudit> ChannelMessageAudits { get; }
    DbSet<ChannelMessageStatsDaily> ChannelMessageStatsDaily { get; }
    DbSet<MessageTemplate> MessageTemplates { get; }
    DbSet<InboxNotification> InboxNotifications { get; }
    DbSet<TelegramConnection> TelegramConnections { get; }
    DbSet<TelegramBotConnection> TelegramBotConnections { get; }
    DbSet<Channel> Channels { get; }
    DbSet<ChannelConnector> ChannelConnectors { get; }
    DbSet<OperatorQueue> OperatorQueues { get; }
    DbSet<TelegramConnectionRateLimit> TelegramConnectionRateLimits { get; }
}
