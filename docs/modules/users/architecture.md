# Users Architecture

Source folder: `modules/users`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.Users` | Project in this module |
| `SufiChain.SufiPlatform.Users.Abstractions` | Project in this module |
| `SufiChain.SufiPlatform.Users.Application` | Project in this module |
| `SufiChain.SufiPlatform.Users.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.Users.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.Users.Domain` | Project in this module |
| `SufiChain.SufiPlatform.Users.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.Users.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.Users.MongoDB` | Project in this module |

## Aggregates

- No type in this module inherits `AggregateRoot`.

## Module classes

- `SufiUsersAbstractionModule`
- `SufiUsersApplicationContractsModule`
- `SufiUsersApplicationModule`
- `SufiUsersBlazorPublicModule`
- `SufiUsersDomainModule`
- `SufiUsersDomainSharedModule`
- `SufiUsersEntityFrameworkCoreModule`
- `SufiUsersMongoDbModule`