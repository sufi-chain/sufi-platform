---
title: SufiTheme package map
description: The five SufiTheme packages and what they depend on.
doc_id: framework.theme.package-map
lang: en
source_lang: en
translation_status: source
type: reference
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
  - kb/type/reference
  - kb/edition/open
  - kb/evidence/implemented
  - kb/lang/en
---

# SufiTheme Package Map

Five packages under `framework/`. They are versioned with `SufiVersion`.

| Package | Depends on (high level) |
| --- | --- |
| `SufiChain.SufiTheme` | `SufiChain.SufiPlatform.UI.Abstractions` |
| `SufiChain.SufiTheme.Blazor` | Core theme + `SufiPlatform.Core`, `SufiPlatform.UI.Blazor`, `Volo.Abp.Security` |
| `SufiChain.SufiTheme.Blazor.Server` | Theme Blazor + `SufiPlatform.Features`, `SufiPlatform.UI.Blazor.Server`, `Volo.Abp.UI`, `Volo.Abp.MultiTenancy` |
| `SufiChain.SufiTheme.Blazor.WebAssembly` | Theme Blazor + `SufiPlatform.UI.Blazor.WebAssembly` + Bundling |
| `SufiChain.SufiTheme.Blazor.WebAssembly.Bundling` | `SufiPlatform.Core`, `SufiPlatform.UI.Abstractions` |

```
Host (Server or WASM)
  └─ SufiTheme.Blazor.Server  or  SufiTheme.Blazor.WebAssembly
       └─ SufiTheme.Blazor
            ├─ SufiTheme (options, layouts registry)
            └─ SufiPlatform.UI.Blazor (+ Core)
                 └─ SufiBlazor (Sb* components, design tokens)
```

## Server-only adapters (typical)

- Branding adapter bridging ABP / platform branding
- Tenant selector visibility
- Permission-aware toolbar contributions
- Quill / EasyMDE on-demand bundles plus `sufi-theme.css` / `sufi-theme-viewport.js`

## Related

- [Overview](sufi-theme-overview.md)
- [Installation](installation.md)
- [Architecture](architecture.md)
