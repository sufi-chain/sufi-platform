using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB;

[ConnectionStringName(HelpDeskLiveChatDbProperties.ConnectionStringName)]
public class LiveChatMongoDbContext : AbpMongoDbContext, ILiveChatMongoDbContext
{
    public IMongoCollection<LiveChatSessionProfile> LiveChatSessionProfiles => Collection<LiveChatSessionProfile>();
    public IMongoCollection<LiveChatHandoffAudit> LiveChatHandoffAudits => Collection<LiveChatHandoffAudit>();
    public IMongoCollection<LiveChatInboxConfig> LiveChatInboxConfigs => Collection<LiveChatInboxConfig>();
    public IMongoCollection<OperatorPresence> OperatorPresence => Collection<OperatorPresence>();

    protected override void CreateModel(IMongoModelBuilder modelBuilder)
    {
        base.CreateModel(modelBuilder);
        modelBuilder.ConfigureLiveChat();
    }
}
