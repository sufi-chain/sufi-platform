using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiCom.MongoDB;

[ConnectionStringName(SufiComDbProperties.ConnectionStringName)]
public interface ISufiComMongoDbContext : IAbpMongoDbContext
{
    IMongoCollection<ChannelMessageAudit> ChannelMessageAudits { get; }
    IMongoCollection<ChannelMessageStatsDaily> ChannelMessageStatsDaily { get; }
    IMongoCollection<MessageTemplate> MessageTemplates { get; }
    IMongoCollection<InboxNotification> InboxNotifications { get; }
    IMongoCollection<TelegramConnection> TelegramConnections { get; }
    IMongoCollection<TelegramBotConnection> TelegramBotConnections { get; }
    IMongoCollection<Channel> Channels { get; }
    IMongoCollection<OperatorQueue> OperatorQueues { get; }
    IMongoCollection<TelegramConnectionRateLimit> TelegramConnectionRateLimits { get; }
}
