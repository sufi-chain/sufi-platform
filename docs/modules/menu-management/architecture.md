# Menu Management Architecture

Source folder: `modules/menus`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.Menus.Application` | Project in this module |
| `SufiChain.SufiPlatform.Menus.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.Menus.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.Menus.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.Menus.Blazor.WebAssembly` | Project in this module |
| `SufiChain.SufiPlatform.Menus.Domain` | Project in this module |
| `SufiChain.SufiPlatform.Menus.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.Menus.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.Menus.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.Menus.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.Menus.MongoDB` | Project in this module |

## Aggregates

- `Menu`
- `MenuItem`

## Module classes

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