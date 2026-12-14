# OpenIddict Architecture

Source folder: `modules/openiddict`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.OpenIddict.AspNetCore` | Project in this module |
| `SufiChain.SufiPlatform.OpenIddict.Domain` | Project in this module |
| `SufiChain.SufiPlatform.OpenIddict.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.OpenIddict.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.Permissions.Domain.OpenIddict` | Project in this module |

## Aggregates

- `OpenIddictApplication`
- `OpenIddictAuthorization`
- `OpenIddictScope`
- `OpenIddictToken`

## Module classes

- `SufiOpenIddictAspNetCoreModule`
- `SufiOpenIddictDomainModule`
- `SufiOpenIddictDomainSharedModule`
- `SufiOpenIddictEntityFrameworkCoreModule`
- `SufiOpenIddictMongoDbModule`
- `SufiPermissionsDomainOpenIddictModule`