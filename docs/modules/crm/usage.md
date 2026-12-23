# SufiCRM Usage

SufiCRM manages contacts and the customer records other modules link to.

## Application services

- `IActivityAppService`
- `ICompanyAppService`
- `IContactAppService`
- `IContactCompanyLinkAppService`
- `IContactInvitationSettingsAppService`
- `IContactOnboardingBridgeAppService`
- `IContactOnboardingOtpAppService`
- `IDealAppService`
- `IPipelineAppService`

## Blazor routes

- `/panel/admin/crm/pipelines`
- `/panel/crm/pipelines`
- `/panel/crm/activities`
- `/panel/crm/companies`
- `/panel/crm/contacts`
- `/panel/admin/crm/contacts`
- `/panel/crm/deals`
- `/panel/admin/crm/deals`
- `/panel/crm/deals/{DealId:guid}`

Permission names for those screens are in [Permissions](permissions.md).