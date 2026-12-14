# SufiForms Installation

CLI module id: `forms`.

CLI feature dependencies: file-manager.

## Module classes

Depend on the module class that matches the host layer you are composing:

- `SufiFormsApplicationContractsModule`
- `SufiFormsApplicationModule`
- `SufiFormsBlazorModule`
- `SufiFormsBlazorServerModule`
- `SufiFormsDomainModule`
- `SufiFormsDomainSharedModule`
- `SufiFormsEntityFrameworkCoreModule`
- `SufiFormsHttpApiClientModule`
- `SufiFormsHttpApiModule`
- `SufiFormsMongoDbModule`
- `SufiFormsPublicBlazorModule`

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.