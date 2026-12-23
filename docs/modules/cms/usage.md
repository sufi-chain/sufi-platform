# SufiCMS Usage

SufiCMS manages content pages, site settings, media, SEO, and public content delivery.

## Application services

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

## Blazor routes

- `/`
- `/{Culture}`
- `/{Culture}/blog`
- `/{Culture}/blog/{Slug}`
- `/{Culture}/contact`
- `/{Culture}/p/{Slug}`
- `/{Culture}/search`
- `/blog`
- `/blog/{Slug}`
- `/contact`
- `/cms/preview/{PageId:guid}`
- `/cms/share/{Token}`
- `/p/{Slug}`
- `/panel/admin/cms/content/{Id:guid}`
- `/panel/admin/cms/partials`
- `/panel/admin/cms/section-templates`
- `/panel/admin/cms/section-templates/{Id:guid}`
- `/panel/admin/cms/site`
- `/panel/admin/cms/templates`
- `/panel/cms`
- `/panel/cms/analytics`
- `/panel/cms/content/{Id:guid}`
- `/panel/cms/engagement`
- `/panel/cms/onboarding`
- `/panel/cms/pages`
- `/panel/cms/pages/{Id:guid}`
- `/panel/cms/posts`
- `/panel/cms/preview/{PageId:guid}`
- `/panel/cms/seo`
- `/search`

Permission names for those screens are in [Permissions](permissions.md).