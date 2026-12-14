# Calendar Usage

Calendar owns calendars, events, recurrence, availability, reminders, public scheduler components, and the Calendar assistant.

## Application services

- `IAvailabilityCalendarAppService`
- `ICalendarEventAppService`
- `ICalendarShareAppService`
- `IFreeBusyAppService`

## Blazor routes

- `/panel/admin/calendar`
- `/panel/admin/calendar/business-hours/{CalendarId:guid}`
- `/panel/admin/calendar/events/{EventId:guid}`
- `/panel/admin/calendar/events/new`
- `/panel/portal/calendar`
- `/panel/portal/calendar/events/{EventId:guid}`
- `/panel/portal/calendar/events/new`
- `/panel/portal/calendar/mobile`
- `/panel/portal/calendar-pro`
- `/panel/portal/calendar-pro/events/{EventId:guid}`
- `/panel/portal/calendar-pro/events/new`
- `/panel/portal/calendar-pro/mobile`

Permission names for those screens are in [Permissions](permissions.md).