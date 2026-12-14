# Calendar Architecture

Source folder: `modules/calendar`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.Calendar.AI` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Application` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Assistant` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Assistant.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Domain` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.Calendar.MongoDB` | Project in this module |

## Aggregates

- `Calendar`
- `CalendarEvent`
- `CalendarShare`

## Module classes

- `SufiCalendarAIModule`
- `SufiCalendarApplicationContractsModule`
- `SufiCalendarApplicationModule`
- `SufiCalendarAssistantBlazorModule`
- `SufiCalendarAssistantModule`
- `SufiCalendarBlazorModule`
- `SufiCalendarBlazorPublicModule`
- `SufiCalendarDomainModule`
- `SufiCalendarDomainSharedModule`
- `SufiCalendarEntityFrameworkCoreModule`
- `SufiCalendarHttpApiClientModule`
- `SufiCalendarHttpApiModule`
- `SufiCalendarMongoDbModule`