# Calendar Installation

This module is part of the platform module tree under `modules/calendar`.

The CLI catalog does not require another first-party module for this id.

## Module classes

Depend on the module class that matches the host layer you are composing:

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

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.