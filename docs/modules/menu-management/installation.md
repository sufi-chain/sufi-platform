# Menu Management Installation

This module is part of the platform module tree under `modules/menus`.

The CLI catalog does not require another first-party module for this id.

## Module classes

Depend on the module class that matches the host layer you are composing:

- `SufiMenusApplicationContractsModule`
- `SufiMenusApplicationModule`
- `SufiMenusBlazorModule`
- `SufiMenusBlazorServerModule`
- `SufiMenusBlazorWebAssemblyModule`
- `SufiMenusDomainModule`
- `SufiMenusDomainSharedModule`
- `SufiMenusEntityFrameworkCoreModule`
- `SufiMenusHttpApiClientModule`
- `SufiMenusHttpApiModule`
- `SufiMenusMongoDbModule`

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.