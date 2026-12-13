---
title: SufiTheme installation
description: How to add the SufiTheme Server or WebAssembly packages to a host.
doc_id: framework.theme.installation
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

# SufiTheme Installation

## Choose the host package

| Host | Package |
| --- | --- |
| Blazor Server / WebApp | `SufiChain.SufiTheme.Blazor.Server` |
| Blazor WebAssembly | `SufiChain.SufiTheme.Blazor.WebAssembly` (+ Bundling) |

Both pull in `SufiChain.SufiTheme.Blazor` and `SufiChain.SufiTheme`.

## Module registration

```csharp
[DependsOn(typeof(SufiThemeBlazorServerModule))] // or SufiThemeBlazorWebAssemblyModule
public class MyHostModule : SufiModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiThemeBlazorOptions>(options =>
        {
            options.Layout = SufiLayouts.DualSidebar;
        });
    }
}
```

Ensure Sufi Platform UI Blazor packages are already in the host dependency graph (`SufiChain.SufiPlatform.UI.Blazor` and Server/WASM variants as needed).

## Routes / layout binding

Hosts typically bind the active layout from options (or a zone resolver), for example:

```razor
@inject IOptions<SufiThemeBlazorOptions> ThemeOptions
@* Use ThemeOptions.Value.Layout or a host ZoneLayoutResolver *@
```

Account pages often use a host-specific account layout instead of the default `AccountLayout`. See [Layouts](layouts.md).

## Related

- [Configuration](configuration.md)
- [Package map](package-map.md)
- [Overview](sufi-theme-overview.md)
