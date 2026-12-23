# SufiCMS Features

SufiCMS manages content pages, site settings, media, SEO, and public content delivery.

## Implemented surface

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

## Routes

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

## Feature names

- `SufiCMS.Analytics`
- `SufiCMS.Blog`
- `SufiCMS.Enable`
- `SufiCMS.Engagement`
- `SufiCMS.Hooshvare`
- `SufiCMS.MaxAiImageGenerationsPerMonth`
- `SufiCMS.MaxAiPageGenerationsPerDay`
- `SufiCMS.Seo`
- `SufiCMS.Usage.MaxLocales`
- `SufiCMS.Usage.MaxPages`