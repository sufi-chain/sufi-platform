using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Webhooks;

public interface ICmsWebhookSubscriptionRepository : IRepository<CmsWebhookSubscription, Guid>
{
    Task<List<CmsWebhookSubscription>> GetActiveListAsync(CancellationToken cancellationToken = default);
}

public interface ICmsWebhookDeliveryRepository : IRepository<CmsWebhookDelivery, Guid>
{
    Task<List<CmsWebhookDelivery>> GetListBySubscriptionAsync(Guid subscriptionId, int maxResultCount = 50, CancellationToken cancellationToken = default);
}
