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
public class SufiComMongoDbContext : AbpMongoDbContext, ISufiComMongoDbContext
{
    public IMongoCollection<ChannelMessageAudit> ChannelMessageAudits => Collection<ChannelMessageAudit>();
    public IMongoCollection<ChannelMessageStatsDaily> ChannelMessageStatsDaily => Collection<ChannelMessageStatsDaily>();
    public IMongoCollection<MessageTemplate> MessageTemplates => Collection<MessageTemplate>();
    public IMongoCollection<InboxNotification> InboxNotifications => Collection<InboxNotification>();
    public IMongoCollection<TelegramConnection> TelegramConnections => Collection<TelegramConnection>();
    public IMongoCollection<TelegramBotConnection> TelegramBotConnections => Collection<TelegramBotConnection>();
    public IMongoCollection<Channel> Channels => Collection<Channel>();
    public IMongoCollection<OperatorQueue> OperatorQueues => Collection<OperatorQueue>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureSufiCom();
    }

    public IMongoCollection<TelegramConnectionRateLimit> TelegramConnectionRateLimits => Collection<TelegramConnectionRateLimit>();
}
