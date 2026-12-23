# SufiForms Usage

SufiForms builds forms, publishes them, and stores submissions.

## Application services

- `IFormCreatorAppService`
- `IFormDataJobAppService`
- `IFormDefinitionAppService`
- `IFormRecordAppService`
- `IFormRecordHooshvareAppService`
- `IFormRecordTagAppService`
- `IFormsSettingsAppService`
- `IPublicFormAppService`

## Blazor routes

- `/f/{FormKey}`
- `/forms/{FormKey}`
- `/forms/public/{FormKey}`
- `/forms/submit/{FormKey}`
- `/public/forms/{FormKey}`
- `/{Culture}/forms/{FormKey}`
- `/panel/admin/forms/definitions`
- `/panel/admin/forms/definitions/create`
- `/panel/admin/forms/designer/{DefinitionId:guid}`
- `/panel/forms/records`
- `/panel/forms/records/{FormKey}`

Permission names for those screens are in [Permissions](permissions.md).