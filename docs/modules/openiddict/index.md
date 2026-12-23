# OpenIddict Module

OAuth 2.0 / OpenID Connect server integration. Domain and AspNetCore layers only — no Blazor admin UI or Application/HttpApi in this module.

## Code location

`sufi-platform/modules/openiddict/`

## Packages

| Layer | Project |
|-------|---------|
| Domain.Shared | `SufiChain.SufiPlatform.OpenIddict.Domain.Shared` |
| Domain | `SufiChain.SufiPlatform.OpenIddict.Domain` |
| AspNetCore | `SufiChain.SufiPlatform.OpenIddict.AspNetCore` |
| EntityFrameworkCore | `SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore` |
| MongoDB | `SufiChain.SufiPlatform.OpenIddict.MongoDB` |
| Permission bridge | `SufiChain.SufiPlatform.Permissions.Domain.OpenIddict` |

## Capabilities

- OpenIddict application, authorization, scope, and token entities + repositories (EF + MongoDB)
- OpenIddict Core store adapters (`OpenIddictApplicationStore`, authorization/scope/token stores) wired in the domain module
- ASP.NET Core host integration for AuthServer tiered solutions (`--tiered`)
- Permission management domain bridge for client applications

## Deferred vs ABP

The module ships store adapters, `OpenIddictDomainMappers`, and `OpenIddictCleanupWorker`. Upstream ABP managers and definition caches are not copied into this module.

## Related

- [Authentication](../../framework/authentication.md)
- [Identity](../identity/index.md)
- [Account](../account/index.md)
- [Security](../../operations/security.md)

## Pages

- [Overview](overview.md)
- [Features](features.md)
- [Installation](installation.md)
- [Configuration](configuration.md)
- [Usage](usage.md)
- [Architecture](architecture.md)
- [Permissions](permissions.md)
- [Settings](settings.md)
- [Extending](extending.md)
- [API](api.md)
