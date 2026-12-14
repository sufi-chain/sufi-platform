using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Increments daily channel statistics when audit rows change state.
/// </summary>
public class ChannelMessageStatsIncrementHandler :
    ILocalEventHandler<ChannelMessageAuditChangedEto>,
    ITransientDependency
{
    protected IChannelMessageStatsDailyRepository StatsRepository { get; }

    public ChannelMessageStatsIncrementHandler(IChannelMessageStatsDailyRepository statsRepository)
    {
        StatsRepository = statsRepository;
    }

    public virtual async Task HandleEventAsync(ChannelMessageAuditChangedEto eventData)
    {
        var delta = ChannelMessageStatsDelta.ForState(eventData.NewState);
        if (delta.SentCount == 0 &&
            delta.DeliveredCount == 0 &&
            delta.FailedCount == 0 &&
            delta.SkippedCount == 0)
        {
            return;
        }

        await StatsRepository.IncrementAsync(
            eventData.TenantId,
            eventData.StatDate,
            eventData.Channel,
            delta);
    }
}
