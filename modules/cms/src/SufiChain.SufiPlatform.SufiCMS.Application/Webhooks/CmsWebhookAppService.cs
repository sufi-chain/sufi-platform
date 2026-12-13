using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCMS.Webhooks;

[Authorize(CMSPermissions.Webhooks.Default)]
public class CmsWebhookAppService : SufiApplicationService, ICmsWebhookAppService
{
    protected ICmsWebhookSubscriptionRepository SubscriptionRepository { get; }
    protected ICmsWebhookDeliveryRepository DeliveryRepository { get; }
    protected IStringEncryptionService Encryption { get; }
    protected CmsWebhookDispatcher Dispatcher { get; }

    public CmsWebhookAppService(
        ICmsWebhookSubscriptionRepository subscriptionRepository,
        ICmsWebhookDeliveryRepository deliveryRepository,
        IStringEncryptionService encryption,
        CmsWebhookDispatcher dispatcher)
    {
        SubscriptionRepository = subscriptionRepository;
        DeliveryRepository = deliveryRepository;
        Encryption = encryption;
        Dispatcher = dispatcher;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<CmsWebhookSubscriptionDto>> GetListAsync()
    {
        var subscriptions = await SubscriptionRepository.GetListAsync();
        return subscriptions.OrderBy(x => x.Name).Select(Map).ToList();
    }

    public virtual async Task<CmsWebhookSecretDto> CreateAsync(CreateUpdateCmsWebhookDto input)
    {
        EnsureValidUrl(input.Url);
        var secret = NewSecret();
        var subscription = new CmsWebhookSubscription(
            GuidGenerator.Create(), input.Name, input.Url, NormalizeEvents(input.Events), Encryption.Encrypt(secret)!, CurrentTenant.Id);
        subscription.Update(input.Name, input.Url, NormalizeEvents(input.Events), input.IsActive);
        await SubscriptionRepository.InsertAsync(subscription, autoSave: true);
        return new CmsWebhookSecretDto { SubscriptionId = subscription.Id, Secret = secret };
    }

    public virtual async Task<CmsWebhookSubscriptionDto> UpdateAsync(Guid id, CreateUpdateCmsWebhookDto input)
    {
        EnsureValidUrl(input.Url);
        var subscription = await SubscriptionRepository.GetAsync(id);
        subscription.Update(input.Name, input.Url, NormalizeEvents(input.Events), input.IsActive);
        await SubscriptionRepository.UpdateAsync(subscription, autoSave: true);
        return Map(subscription);
    }

    public virtual Task DeleteAsync(Guid id) => SubscriptionRepository.DeleteAsync(id);

    public virtual async Task<CmsWebhookSecretDto> RotateSecretAsync(Guid id)
    {
        var subscription = await SubscriptionRepository.GetAsync(id);
        var secret = NewSecret();
        subscription.SetSecret(Encryption.Encrypt(secret)!);
        await SubscriptionRepository.UpdateAsync(subscription, autoSave: true);
        return new CmsWebhookSecretDto { SubscriptionId = subscription.Id, Secret = secret };
    }

    public virtual async Task<List<CmsWebhookDeliveryDto>> GetDeliveriesAsync(Guid id)
    {
        var deliveries = await DeliveryRepository.GetListBySubscriptionAsync(id);
        return deliveries.Select(d => new CmsWebhookDeliveryDto
        {
            Id = d.Id,
            Event = d.Event,
            Attempt = d.Attempt,
            StatusCode = d.StatusCode,
            Succeeded = d.Succeeded,
            Error = d.Error,
            DurationMs = d.DurationMs,
            CreationTime = d.CreationTime
        }).ToList();
    }

    public virtual async Task SendTestAsync(Guid id)
    {
        var subscription = await SubscriptionRepository.GetAsync(id);
        await Dispatcher.EnqueueAsync(subscription, CmsWebhookEvents.Test, new { message = "SufiCMS webhook test" });
    }

    protected static void EnsureValidUrl(string url)
    {
        if (!CmsPublicHttp.IsAllowedUrl(url))
        {
            throw new BusinessException(CMSErrorCodes.WebhookUrlInvalid).WithData("url", url);
        }
    }

    protected static List<string> NormalizeEvents(IEnumerable<string> events)
    {
        var known = CmsWebhookEvents.All.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selected = events.Where(known.Contains).Select(e => e.ToLowerInvariant()).Distinct().ToList();
        return selected.Count == 0 ? CmsWebhookEvents.All.ToList() : selected;
    }

    protected static string NewSecret() => "whsec_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    protected static CmsWebhookSubscriptionDto Map(CmsWebhookSubscription s) => new()
    {
        Id = s.Id,
        CreationTime = s.CreationTime,
        CreatorId = s.CreatorId,
        LastModificationTime = s.LastModificationTime,
        LastModifierId = s.LastModifierId,
        Name = s.Name,
        Url = s.Url,
        Events = s.Events.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        IsActive = s.IsActive,
        LastStatus = s.LastStatus,
        LastDeliveredAt = s.LastDeliveredAt,
        FailureCount = s.FailureCount
    };
}
