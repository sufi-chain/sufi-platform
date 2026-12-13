using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCMS.Media;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCMS.Webhooks;

public static class CmsWebhookEvents
{
    public const string PagePublished = "page.published";
    public const string PageUnpublished = "page.unpublished";
    public const string PageDeleted = "page.deleted";
    public const string Test = "webhook.test";

    public static readonly string[] All = { PagePublished, PageUnpublished, PageDeleted };

    public const string SignatureHeader = "X-SufiCMS-Signature";
    public const string TimestampHeader = "X-SufiCMS-Timestamp";
    public const string EventHeader = "X-SufiCMS-Event";
    public const string DeliveryHeader = "X-SufiCMS-Delivery";

    /// <summary>Receivers verify <c>sha256=HEX(HMAC_SHA256(secret, timestamp + "." + body))</c>.</summary>
    public static string Sign(string secret, string timestamp, string body)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return "sha256=" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(timestamp + "." + body))).ToLowerInvariant();
    }
}

[Serializable]
[BackgroundJobName("SufiCMS.WebhookDelivery")]
public class CmsWebhookDeliveryArgs : IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid SubscriptionId { get; set; }
    public Guid DeliveryKey { get; set; }
    public string Event { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int Attempt { get; set; } = 1;
}

public class CmsWebhookDispatcher : ITransientDependency
{
    protected ICmsWebhookSubscriptionRepository SubscriptionRepository { get; }
    protected IBackgroundJobManager BackgroundJobManager { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IClock Clock { get; }

    public CmsWebhookDispatcher(
        ICmsWebhookSubscriptionRepository subscriptionRepository,
        IBackgroundJobManager backgroundJobManager,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IClock clock)
    {
        SubscriptionRepository = subscriptionRepository;
        BackgroundJobManager = backgroundJobManager;
        GuidGenerator = guidGenerator;
        CurrentTenant = currentTenant;
        Clock = clock;
    }

    public virtual async Task DispatchAsync(string eventName, object data)
    {
        var subscriptions = (await SubscriptionRepository.GetActiveListAsync()).Where(s => s.Handles(eventName)).ToList();
        foreach (var subscription in subscriptions)
        {
            await EnqueueAsync(subscription, eventName, data);
        }
    }

    public virtual Task EnqueueAsync(CmsWebhookSubscription subscription, string eventName, object data)
    {
        var deliveryKey = GuidGenerator.Create();
        var body = JsonSerializer.Serialize(new
        {
            id = deliveryKey,
            @event = eventName,
            occurredAt = Clock.Now,
            tenantId = CurrentTenant.Id,
            data
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        return BackgroundJobManager.EnqueueAsync(new CmsWebhookDeliveryArgs
        {
            TenantId = CurrentTenant.Id,
            SubscriptionId = subscription.Id,
            DeliveryKey = deliveryKey,
            Event = eventName,
            Body = body
        });
    }
}

public class CmsWebhookDeliveryJob : AsyncBackgroundJob<CmsWebhookDeliveryArgs>, ITransientDependency
{
    public const int MaxAttempts = 5;

    protected ICmsWebhookSubscriptionRepository SubscriptionRepository { get; }
    protected ICmsWebhookDeliveryRepository DeliveryRepository { get; }
    protected IStringEncryptionService Encryption { get; }
    protected IBackgroundJobManager BackgroundJobManager { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }
    protected IClock Clock { get; }

    public CmsWebhookDeliveryJob(
        ICmsWebhookSubscriptionRepository subscriptionRepository,
        ICmsWebhookDeliveryRepository deliveryRepository,
        IStringEncryptionService encryption,
        IBackgroundJobManager backgroundJobManager,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator,
        IUnitOfWorkManager unitOfWorkManager,
        IClock clock)
    {
        SubscriptionRepository = subscriptionRepository;
        DeliveryRepository = deliveryRepository;
        Encryption = encryption;
        BackgroundJobManager = backgroundJobManager;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
        UnitOfWorkManager = unitOfWorkManager;
        Clock = clock;
    }

    public override async Task ExecuteAsync(CmsWebhookDeliveryArgs args)
    {
        using var tenantScope = CurrentTenant.Change(args.TenantId);
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

        var subscription = await SubscriptionRepository.FindAsync(args.SubscriptionId);
        if (subscription == null || (!subscription.IsActive && args.Event != CmsWebhookEvents.Test))
        {
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        int? statusCode = null;
        string? error = null;
        try
        {
            var secret = Encryption.Decrypt(subscription.SecretEncrypted) ?? string.Empty;
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            using var request = new HttpRequestMessage(HttpMethod.Post, subscription.Url)
            {
                Content = new StringContent(args.Body, Encoding.UTF8, "application/json")
            };
            request.Headers.Add(CmsWebhookEvents.EventHeader, args.Event);
            request.Headers.Add(CmsWebhookEvents.DeliveryHeader, args.DeliveryKey.ToString("D"));
            request.Headers.Add(CmsWebhookEvents.TimestampHeader, timestamp);
            request.Headers.Add(CmsWebhookEvents.SignatureHeader, CmsWebhookEvents.Sign(secret, timestamp, args.Body));

            using var response = await CmsPublicHttp.Client.SendAsync(request);
            statusCode = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                error = "HTTP " + statusCode;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            error = ex.Message;
            Logger.LogWarning(ex, "CMS webhook delivery failed for subscription {SubscriptionId}.", subscription.Id);
        }

        stopwatch.Stop();
        var succeeded = error == null;
        await DeliveryRepository.InsertAsync(new CmsWebhookDelivery(
            GuidGenerator.Create(), subscription.Id, args.Event, args.Attempt, statusCode, succeeded, Truncate(error), stopwatch.ElapsedMilliseconds, args.TenantId));

        if (succeeded)
        {
            subscription.RecordSuccess(statusCode?.ToString() ?? "OK", Clock.Now);
        }
        else
        {
            subscription.RecordFailure(Truncate(error) ?? "Failed", Clock.Now, CMSConsts.WebhookMaxFailures);
        }

        await SubscriptionRepository.UpdateAsync(subscription);
        await uow.CompleteAsync();

        if (!succeeded && args.Attempt < MaxAttempts && subscription.IsActive)
        {
            args.Attempt++;
            await BackgroundJobManager.EnqueueAsync(args, delay: TimeSpan.FromMinutes(Math.Pow(2, args.Attempt)));
        }
    }

    private static string? Truncate(string? value) =>
        value == null ? null : value.Length <= CMSConsts.MaxWebhookStatusLength ? value : value[..CMSConsts.MaxWebhookStatusLength];
}

public class CmsWebhookEventHandler :
    IDistributedEventHandler<CMSContentPublishedEto>,
    IDistributedEventHandler<CMSContentUnpublishedEto>,
    IDistributedEventHandler<CMSContentDeletedEto>,
    ITransientDependency
{
    protected CmsWebhookDispatcher Dispatcher { get; }
    protected ICurrentTenant CurrentTenant { get; }

    public CmsWebhookEventHandler(CmsWebhookDispatcher dispatcher, ICurrentTenant currentTenant)
    {
        Dispatcher = dispatcher;
        CurrentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(CMSContentPublishedEto eventData)
    {
        using (CurrentTenant.Change(eventData.TenantId))
        {
            await Dispatcher.DispatchAsync(CmsWebhookEvents.PagePublished, new
            {
                pageId = eventData.PageId,
                kind = eventData.Kind.ToString(),
                slug = eventData.Slug,
                culture = eventData.Culture,
                hash = eventData.PublishedHash
            });
        }
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(CMSContentUnpublishedEto eventData)
    {
        using (CurrentTenant.Change(eventData.TenantId))
        {
            await Dispatcher.DispatchAsync(CmsWebhookEvents.PageUnpublished, new { pageId = eventData.PageId, kind = eventData.Kind.ToString(), slug = eventData.Slug });
        }
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(CMSContentDeletedEto eventData)
    {
        using (CurrentTenant.Change(eventData.TenantId))
        {
            await Dispatcher.DispatchAsync(CmsWebhookEvents.PageDeleted, new { pageId = eventData.PageId, kind = eventData.Kind.ToString(), slug = eventData.Slug });
        }
    }
}
