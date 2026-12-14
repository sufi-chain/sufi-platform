# Calendar Features

Calendar owns calendars, events, recurrence, availability, reminders, public scheduler components, and the Calendar assistant.

## Implemented surface

- `IAvailabilityCalendarAppService`
- `ICalendarEventAppService`
- `ICalendarShareAppService`
- `IFreeBusyAppService`

## Routes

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

## Feature names

- `SufiCalendar.Assistant`