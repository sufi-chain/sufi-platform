# SufiForms Features

SufiForms builds forms, publishes them, and stores submissions.

## Implemented surface

- `IFormCreatorAppService`
- `IFormDataJobAppService`
- `IFormDefinitionAppService`
- `IFormRecordAppService`
- `IFormRecordHooshvareAppService`
- `IFormRecordTagAppService`
- `IFormsSettingsAppService`
- `IPublicFormAppService`

## Routes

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

## Feature names

- `SufiForms.AgentFill`
- `SufiForms.Enable`
- `SufiForms.Export`
- `SufiForms.Import`
- `SufiForms.Usage.MaxForms`
- `SufiForms.Usage.MaxRecordsPerForm`
- `SufiForms.Usage.MaxSubmissionsPerMonth`