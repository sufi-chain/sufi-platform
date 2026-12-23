---
title: SufiTheme shell components
description: The shell components SufiTheme uses for navigation chrome.
doc_id: framework.theme.shell-components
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

# SufiTheme Shell Components

Chrome components under `SufiChain.SufiTheme.Blazor`. Platform-owned pieces are noted separately.

## Layouts

| Component | Role |
| --- | --- |
| `SideMenuLayout` | Classic sidebar + top bar shell |
| `TopMenuLayout` | Header-first navigation |
| `DualSidebarLayout` | Icon rail + expandable panel |
| `MobileLayout` | Full-screen mobile workspace with bottom shortcuts and drawer navigation |
| `EmptyLayout` | Minimal wrapper (no chrome) |
| `SufiLayoutBase` | Shared layout base |

Account: `AccountLayout` from Sufi Platform UI (registered as `SufiLayouts.Account`).

## Shell / chrome

| Component | Role |
| --- | --- |
| `SufiAppShell` | Outer shell composition |
| `SufiSidebar` | Primary sidebar |
| `SufiDualSidebar` | Dual-sidebar composition |
| `SufiIconRail` | DualSidebar icon rail |
| `SufiExpandPanel` | DualSidebar expandable panel |
| `SufiTopBar` | Main top bar (toolbars, page toolbar slot) |
| `SufiFooterCopyright` | Footer copyright |
| `MobileHeader` | Mobile header (logo + page actions; DualSidebar does not show title/breadcrumbs in this bar) |
| `MobileBottomMenu` | Mobile bottom navigation |
| `MobileTopBarLogo` | Mobile logo slot |

## Navigation & user

| Component | Role |
| --- | --- |
| `MenuItemRenderer` | Renders menu trees |
| `IconRailNavItem` | Rail nav item |
| `SidebarUserAvatar` | User affordance in sidebar/rail footer (not a top-toolbar user menu) |
| `SidebarUserProfile` | Profile section in sidebar |

## Host wiring helpers

`Routes`, `App`, `RedirectToLogin` (and WASM auth pages in the WebAssembly package).

## Platform UI-owned

- `SufiBreadcrumbs` — rendered when `ShowBreadcrumbs` is true (`SufiChain.SufiPlatform.UI.Blazor`)
- `AccountLayout` — account/auth pages (`SufiChain.SufiPlatform.UI.Blazor`)

## Related

- [Layouts](layouts.md)
- [Toolbars](toolbars.md)
- [Architecture](architecture.md)
