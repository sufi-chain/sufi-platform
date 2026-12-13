---
title: SufiTheme public navigation
description: How public and knowledge-base menus plug into the SufiTheme shell.
doc_id: framework.theme.public-navigation
lang: en
source_lang: en
translation_status: source
type: guide
area: ui
audience: [developers]
status: active
evidence: implemented
edition: open
packages:
  - SufiChain.SufiTheme
  - SufiChain.SufiTheme.Blazor
  - SufiChain.SufiTheme.Blazor.Server
  - SufiChain.SufiTheme.Blazor.WebAssembly
  - SufiChain.SufiTheme.Blazor.WebAssembly.Bundling
reviewed: 2026-12-14
tags:
  - kb/area/ui
  - kb/audience/developers
  - kb/status/active
  - kb/type/guide
  - kb/edition/open
  - kb/evidence/implemented
  - kb/lang/en
---

# SufiTheme Public Navigation

SufiTheme does **not** ship a separate public layout component. `StandardLayouts.Public` resolves to the same shell as `StandardLayouts.Application` (see [Layouts](layouts.md)).

Public-facing products differentiate UX through **navigation data**, not a different layout file.

## IPublicMenuProvider

| Implementation | Behavior |
| --- | --- |
| `NullPublicMenuProvider` | Default — empty menu |
| Host replacement | `Replace(ServiceDescriptor…)` with a host provider |

Registration in `SufiThemeBlazorModule`:

```csharp
services.AddSingleton<IPublicMenuProvider, NullPublicMenuProvider>();
```

## Development host example

`hosts/SufiChane.SufiPlatform` registers `SufiPlatformPublicMenuProvider` in `SufiPlatformModule`:

```csharp
context.Services.Replace(
    ServiceDescriptor.Scoped<IPublicMenuProvider, SufiPlatformPublicMenuProvider>());
```

That provider loads public/KB menu items while admin navigation continues to use module `IMenuContributor` entries.

## When to use Public vs Application

Use `StandardLayouts.Public` when a page should be tagged public for layout resolution — it still gets the same `SideMenu` / `TopMenu` / `DualSidebar` component from `SufiThemeBlazorOptions.Layout`.

Combine with:

- `IPublicMenuProvider` for public nav content
- Host zone/routing logic for account vs app vs public areas

## Related

- [Layouts](layouts.md)
- [Configuration](configuration.md)
- [Architecture](architecture.md)
- SufiBlazor shell ownership: [SufiBlazor](https://github.com/sufi-chain/sufi-blazor)
