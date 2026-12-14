using SufiChain.SufiPlatform.SufiCom.Chat.Bot.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public class BotLifecyclePublisher : ITransientDependency
{
    protected IDistributedEventBus EventBus { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IClock Clock { get; }

    public BotLifecyclePublisher(
        IDistributedEventBus eventBus,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        EventBus = eventBus;
        GuidGenerator = guidGenerator;
        Clock = clock;
    }

    public virtual Task PublishIntakeCompletedAsync(BotSessionState session)
    {
        return EventBus.PublishAsync(new ChatBotIntakeCompletedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = session.TenantId,
            OccurredAt = Clock.Now,
            SessionStateId = session.Id,
            ChatSessionId = session.ChatSessionId,
            BotDefinitionId = session.BotDefinitionId,
            FlowId = session.FlowId,
            FlowVersion = session.FlowVersion
        });
    }

    public virtual Task PublishHandoffAsync(BotSessionState session)
    {
        return EventBus.PublishAsync(new ChatBotHandoffEto
        {
            Id = GuidGenerator.Create(),
            TenantId = session.TenantId,
            OccurredAt = Clock.Now,
            SessionStateId = session.Id,
            ChatSessionId = session.ChatSessionId,
            BotDefinitionId = session.BotDefinitionId,
            ChannelType = session.ChannelType
        });
    }
}
