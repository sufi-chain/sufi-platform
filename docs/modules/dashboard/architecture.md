# Dashboard Architecture

Source folder: `modules/dashboard`.

This module does not ship an EF Core project or a MongoDB project.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.Dashboard.Application` | Project in this module |
| `SufiChain.SufiPlatform.Dashboard.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.Dashboard.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.Dashboard.Domain` | Project in this module |
| `SufiChain.SufiPlatform.Dashboard.Domain.Shared` | Project in this module |

## Aggregates

- No type in this module inherits `AggregateRoot`.

## Module classes

- `SufiDashboardApplicationContractsModule`
- `SufiDashboardApplicationModule`
- `SufiDashboardBlazorModule`
- `SufiDashboardDomainModule`
- `SufiDashboardDomainSharedModule`