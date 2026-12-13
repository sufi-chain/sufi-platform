namespace SufiChain.SufiPlatform.SufiCMS;

public static class CmsWebhookEvents
{
    public const string PagePublished = "page.published";
    public const string PageUnpublished = "page.unpublished";
    public const string PageDeleted = "page.deleted";

    public const string SignatureHeader = "X-SufiCMS-Signature";
    public const string EventHeader = "X-SufiCMS-Event";
    public const string DeliveryHeader = "X-SufiCMS-Delivery";

    public static readonly string[] All = [PagePublished, PageUnpublished, PageDeleted];
}
