# Tags Management Module

Tag definitions and tag-to-entity link management with admin Blazor pages.

## Code location

`sufi-platform/modules/tags/`

## Packages

Package segment: **`Tags`** (`SufiChain.SufiPlatform.Tags.*`).

| Layer | Notes |
|-------|-------|
| Domain.Shared / Domain | Tags, tag links, permissions |
| Application[.Contracts] | Tag and tag-link app services |
| HttpApi[.Client] | HTTP surface |
| Blazor / Blazor.Server | Admin UI only (no Public layer) |
| EntityFrameworkCore / MongoDB | Dual persistence |

## Capabilities

- Tag CRUD
- Tag link assign / unassign
- Policy provider for permission-gated tag operations

## Permissions

- `SufiTags.Tags` — Create, Update, Delete
- `SufiTags.TagLinks` — Assign, Unassign
- `SufiTags.Relations` — ManageDefinitions, Mutate, Review
- `SufiTags.Settings`

The full list is in [Permissions](permissions.md).

## Related

- [Package Map](../../reference/package-map.md)
- [Module Catalog](../index.md)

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
