# Calendar API

## Application service contracts

- `IAvailabilityCalendarAppService`
- `ICalendarEventAppService`
- `ICalendarShareAppService`
- `IFreeBusyAppService`

## HTTP controllers

- `AvailabilityCalendarController`
- `CalendarCatalogIntegrationController`
- `CalendarController`
- `CalendarEventController`
- `CalendarShareController`
- `FreeBusyController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.