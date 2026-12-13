using SufiChain.SufiPlatform.SufiCMS;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// Copies a verified custom domain onto the host tenant index, then drops the public
/// host map. The distributed event only drops the map on other processes. The writer
/// already updated the host database.
/// </summary>
public class CmsPublicHostMapInvalidator :
    ILocalEventHandler<EntityCreatedEventData<CmsCustomDomain>>,
    ILocalEventHandler<EntityUpdatedEventData<CmsCustomDomain>>,
    ILocalEventHandler<EntityDeletedEventData<CmsCustomDomain>>,
    IDistributedEventHandler<CmsPublicHostMapInvalidatedEto>,
    ITransientDependency
{
    private readonly ICmsPublicHostGate _gate;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly CmsCustomDomainHostIndex _index;

    public CmsPublicHostMapInvalidator(
        ICmsPublicHostGate gate,
        IDistributedEventBus distributedEventBus,
        CmsCustomDomainHostIndex index)
    {
        _gate = gate;
        _distributedEventBus = distributedEventBus;
        _index = index;
    }

    public virtual Task HandleEventAsync(EntityCreatedEventData<CmsCustomDomain> eventData) =>
        ApplyAsync(eventData.Entity, removed: false);

    public virtual Task HandleEventAsync(EntityUpdatedEventData<CmsCustomDomain> eventData) =>
        ApplyAsync(eventData.Entity, removed: eventData.Entity.Status != CmsCustomDomainStatus.Verified);

    public virtual Task HandleEventAsync(EntityDeletedEventData<CmsCustomDomain> eventData) =>
        ApplyAsync(eventData.Entity, removed: true);

    public virtual Task HandleEventAsync(CmsPublicHostMapInvalidatedEto eventData) =>
        _gate.InvalidateAsync();

    private async Task ApplyAsync(CmsCustomDomain domain, bool removed)
    {
        await _index.ApplyAsync(domain, removed);
        await _gate.InvalidateAsync();
        await _distributedEventBus.PublishAsync(new CmsPublicHostMapInvalidatedEto
        {
            Id = Guid.NewGuid(),
            TenantId = domain.TenantId,
            Host = domain.Host,
            OccurredAt = DateTime.UtcNow,
            Source = "SufiCMS",
            SourceId = domain.Id.ToString()
        });
    }
}
