# Tags Management Architecture

Source folder: `modules/tags`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.Tags.Application` | Project in this module |
| `SufiChain.SufiPlatform.Tags.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.Tags.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.Tags.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.Tags.Domain` | Project in this module |
| `SufiChain.SufiPlatform.Tags.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.Tags.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.Tags.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.Tags.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.Tags.MongoDB` | Project in this module |

## Aggregates

- `EntityRelation`
- `Tag`
- `TagRelationDefinition`
- `TagRelationMutationReceipt`

## Module classes

- `SufiTagsApplicationContractsModule`
- `SufiTagsApplicationModule`
- `SufiTagsBlazorModule`
- `SufiTagsBlazorServerModule`
- `SufiTagsDomainModule`
- `SufiTagsDomainSharedModule`
- `SufiTagsEntityFrameworkCoreModule`
- `SufiTagsHttpApiClientModule`
- `SufiTagsHttpApiModule`
- `SufiTagsMongoDbModule`