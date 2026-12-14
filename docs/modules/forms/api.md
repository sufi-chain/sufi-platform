# SufiForms API

## Application service contracts

- `IFormCreatorAppService`
- `IFormDataJobAppService`
- `IFormDefinitionAppService`
- `IFormRecordAppService`
- `IFormRecordHooshvareAppService`
- `IFormRecordTagAppService`
- `IFormsSettingsAppService`
- `IPublicFormAppService`

## HTTP controllers

- `FormCreatorController`
- `FormDataJobController`
- `FormDefinitionController`
- `FormRecordController`
- `FormRecordHooshvareController`
- `FormRecordTagController`
- `FormRecordTagsLookupController`
- `PublicFormController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.