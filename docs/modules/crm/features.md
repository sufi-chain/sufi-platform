# SufiCRM Features

SufiCRM manages contacts and the customer records other modules link to.

## Implemented surface

- `IActivityAppService`
- `ICompanyAppService`
- `IContactAppService`
- `IContactCompanyLinkAppService`
- `IContactInvitationSettingsAppService`
- `IContactOnboardingBridgeAppService`
- `IContactOnboardingOtpAppService`
- `IDealAppService`
- `IPipelineAppService`

## Routes

- `/panel/admin/crm/pipelines`
- `/panel/crm/pipelines`
- `/panel/crm/activities`
- `/panel/crm/companies`
- `/panel/crm/contacts`
- `/panel/admin/crm/contacts`
- `/panel/crm/deals`
- `/panel/admin/crm/deals`
- `/panel/crm/deals/{DealId:guid}`

## Feature names

- `SufiCRM.ChannelSenderMatch`
- `SufiCRM.Deals.Enable`
- `SufiCRM.Enable`
- `SufiCRM.OnboardingHooshvare`
- `SufiCRM.Usage.MaxContacts`
- `SufiCRM.Usage.MaxInvitationsPerMonth`