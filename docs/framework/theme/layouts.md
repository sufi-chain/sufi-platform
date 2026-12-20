---
title: SufiTheme layouts
description: Side menu, top menu, dual sidebar, and the other SufiTheme shells.
doc_id: framework.theme.layouts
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

# SufiTheme Layouts

Layout variants in SufiTheme and when each fits a host.

## Available layouts

| Layout | When to use it |
| --- | --- |
| `SideMenuLayout` | Default application shell with collapsible sidebar, top bar, breadcrumbs, and optional footer |
| `TopMenuLayout` | Smaller navigation surface that lives in the header |
| `DualSidebarLayout` | Two-level navigation: icon rail + expandable panel |
| `MobileLayout` | Full-screen mobile workspace with bottom shortcuts and drawer navigation |
| `AccountLayout` | Authentication and account pages (defined in Sufi Platform UI) |
| `EmptyLayout` | Full-screen, embedded, or print-oriented pages |

Configure the default with `SufiThemeBlazorOptions.Layout = SufiLayouts.SideMenu` (or `TopMenu` / `DualSidebar` / `Mobile`). See [Configuration](configuration.md).

## DualSidebar specifics

Controlled by options:

- `IconRailDarkMode`, `IconRailHomeUrl`
- `ExpandOnHover`
- `CollapsedSidebar` / `ShowSidebarToggle`

Shell pieces: `SufiIconRail`, `SufiExpandPanel`, `SufiDualSidebar` — see [Shell components](shell-components.md).

## Account layout (external definition)

`AccountLayout` is defined in Sufi Platform UI (`SufiChain.SufiPlatform.UI.Blazor.Layouts`). At startup, SufiTheme registers:

```csharp
SufiLayouts.Account = typeof(AccountLayout); // SufiChain.SufiPlatform.UI.Blazor.Layouts
```

Hosts may override account routes. The development host uses `SufiPlatformAccountLayout` for tenant-branded account pages.

## Public layout (same shell as Application)

`StandardLayouts.Public` maps to the same type as Application (`SufiThemeBlazorOptions.Layout`). There is no separate public layout component.

For public-facing **navigation**, use `IPublicMenuProvider`. See [Public navigation](public-navigation.md).

## Common behavior

- Responsive navigation, including mobile header / bottom menu
- DualSidebar mobile hides visual page title and breadcrumbs in the content area (screen-reader heading remains) and uses compact content padding
- Dark mode and RTL through `SbThemeProvider`
- Menu rendering through `IMenuManager`
- Shared layout hooks and toolbar composition

## How to choose

- `SideMenuLayout` — most admin / back-office hosts
- `TopMenuLayout` — simpler products with shallow navigation
- `DualSidebarLayout` — dense module catalogs and dual-level IA
- `MobileLayout` — dedicated mobile-first workspaces that need maximum content space and persistent navigation
- `AccountLayout` — sign-in, register, recovery
- `EmptyLayout` — pages that must not inherit app chrome

## Related

- [Architecture](architecture.md)
- [Shell components](shell-components.md)
- [Installation](installation.md)
