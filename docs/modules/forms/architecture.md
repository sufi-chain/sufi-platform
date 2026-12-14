# SufiForms Architecture

Source folder: `modules/forms`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiForms.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiForms.MongoDB` | Project in this module |

## Aggregates

- `FormDataJob`
- `FormDefinition`
- `FormRecord`

## Module classes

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