# SufiCMS Architecture

Source folder: `modules/cms`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiCMS.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiCMS.Public.Blazor` | Project in this module |

## Aggregates

- `AnalyticsEvent`
- `CmsCustomDomain`
- `CmsMediaUsage`
- `CmsPendingAction`
- `CmsPreviewShareToken`
- `CmsWebhookDelivery`
- `CmsWebhookSubscription`
- `Comment`
- `CommentThread`
- `Page`
- `PageRevision`
- `Rating`
- `Reaction`
- `RedirectRule`
- `RobotsTxt`
- `SiteSettings`

## Module classes

- `SufiCMSApplicationContractsModule`
- `SufiCMSApplicationModule`
- `SufiCMSBlazorModule`
- `SufiCMSBlazorServerModule`
- `SufiCMSDomainModule`
- `SufiCMSDomainSharedModule`
- `SufiCMSEntityFrameworkCoreModule`
- `SufiCMSHttpApiClientModule`
- `SufiCMSHttpApiModule`
- `SufiCMSMongoDbModule`
- `SufiCMSPublicBlazorModule`