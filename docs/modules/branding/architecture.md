# Branding Architecture

Source folder: `modules/branding`.

This module does not ship an EF Core project or a MongoDB project.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.Branding.Application` | Project in this module |
| `SufiChain.SufiPlatform.Branding.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.Branding.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.Branding.Domain` | Project in this module |
| `SufiChain.SufiPlatform.Branding.Domain.Shared` | Project in this module |

## Aggregates

- No type in this module inherits `AggregateRoot`.

## Module classes

- `SufiBrandingApplicationContractsModule`
- `SufiBrandingApplicationModule`
- `SufiBrandingBlazorModule`
- `SufiBrandingDomainModule`
- `SufiBrandingDomainSharedModule`