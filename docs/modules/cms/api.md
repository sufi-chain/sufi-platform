# SufiCMS API

## Application service contracts

- `IAnalyticsAppService`
- `IBlogIndexAppService`
- `ICmsCustomDomainAppService`
- `ICmsDeliveryAppService`
- `ICmsInlineEditAppService`
- `ICmsMediaAppService`
- `ICmsPageTagAppService`
- `ICmsPendingActionAppService`
- `ICmsPreviewAppService`
- `ICmsPreviewShareAppService`
- `ICmsReviewAppService`
- `ICmsSettingsAppService`
- `ICmsSiteTransferAppService`
- `ICmsWebhookAppService`
- `IEngagementModerationAppService`
- `IPageAppService`
- `IPageRevisionAppService`
- `IPublicAnalyticsAppService`
- `IPublicCmsAppService`
- `IPublicCmsMediaAppService`
- `IPublicCmsTagAppService`
- `IPublicEngagementAppService`
- `IPublicSeoAppService`
- `IRedirectAppService`
- `IRobotsAppService`
- `ISeoAppService`
- `ISiteSettingsAppService`

## HTTP controllers

- `AnalyticsController`
- `CmsDeliveryController`
- `CmsInlineEditController`
- `CmsMediaController`
- `CmsPageTagController`
- `CmsPendingActionController`
- `CmsPreviewController`
- `CmsPreviewShareController`
- `CmsPublicFileController`
- `CmsReviewController`
- `CmsSiteTransferController`
- `CmsWebhookController`
- `EngagementModerationController`
- `PageController`
- `PageRevisionController`
- `PublicAnalyticsController`
- `PublicCmsTagController`
- `PublicEngagementController`
- `PublicSeoController`
- `SeoController`
- `SiteSettingsController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.