# SufiCMS Installation

CLI module id: `cms`.

CLI feature dependencies: file-manager, tags, menus.

## Module classes

Depend on the module class that matches the host layer you are composing:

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

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.